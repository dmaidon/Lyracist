// Edited on Dec 15, 2026 @ 07:49:00 -> Extract repeated header/MIME/log/collation constants, use Select in FirstLanUnicastIPv4, await using dbContext, and clean up SonarLint messages
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Lyracist.Core.Interfaces;
using Lyracist.ViewModels;
using Lyracist.Models;

namespace Lyracist.Services.Tablet;

public class TabletLyricsServer(
    IRequestService requests,
    RotationViewModel rotation,
    ILibraryService library,
    IOccasionService occasions,
    KaraokeViewModel karaoke,
    Lyracist.Windows.ScaryokeWindow scaryokeWindow) : ITabletLyricsServer
{
    private WebApplication? _webApp;
    private CancellationTokenSource? _cts;
    private Task? _serverTask;
    private readonly IRequestService _requests = requests;
    private readonly RotationViewModel _rotation = rotation;
    private readonly ILibraryService _library = library;
    private readonly IOccasionService _occasions = occasions;
    private readonly KaraokeViewModel _karaoke = karaoke;
    private readonly Lyracist.Windows.ScaryokeWindow _scaryokeWindow = scaryokeWindow;

    // Name -> (claiming device's token, sliding expiry). A claim frees itself up for a new
    // device to take once it goes stale, instead of permanently owning the name until the
    // server process restarts.
    private sealed record TokenClaim(string Token, DateTime ExpiresAtUtc);
    private static readonly TimeSpan TokenClaimTtl = TimeSpan.FromHours(6);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, TokenClaim> _singerTokens = new(StringComparer.OrdinalIgnoreCase);
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _ratedTokens = new();
    private string _lastRatedPerformanceKey = string.Empty;
    private readonly SemaphoreSlim _ratingLock = new(1, 1);

    public sealed record PatronBuzzEventDto(
        string Id,
        string SingerName,
        string DuetPartnerName,
        string Song,
        string Artist,
        string Level);

    private readonly object _buzzEventsLock = new();
    private readonly List<(DateTime CreatedUtc, PatronBuzzEventDto Event)> _recentBuzzEvents = [];

    private const string MobilePortalWritePolicy = "mobile-portal-write";
    private const string MobilePortalSearchPolicy = "mobile-portal-search";
    private const string LogAppName = "Lyracist";
    private const string HtmlContentType = "text/html";
    private const string SessionTokenHeader = "X-Session-Token";
    private const string SessionTokenRequiredMessage = "Session token is required.";
    private const string SingerNameRequiredMessage = "Singer name is required.";
    private const string NoCaseCollation = "NOCASE";

    // Generous caps on mobile-submitted text: enough for any real request, small enough that a
    // buggy or malicious phone can't bloat the request queue/DB with oversized repeated payloads.
    private const int MaxNameLength = 100;

    private const int MaxTitleOrArtistLength = 200;
    private const int MaxNotesLength = 500;
    private const int MaxShortFieldLength = 50;

    private static bool ExceedsLength(string? value, int max) => value != null && value.Length > max;

    private static System.Net.IPAddress? GetLocalLanIp()
    {
        try
        {
            using var socket = new System.Net.Sockets.Socket(System.Net.Sockets.AddressFamily.InterNetwork, System.Net.Sockets.SocketType.Dgram, 0);
            socket.Connect("8.8.8.8", 65530);
            if (socket.LocalEndPoint is System.Net.IPEndPoint endPoint)
            {
                return endPoint.Address;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"GetLocalLanIp UDP probe fallback: {ex.Message}");
            return FindActiveAdapterIPv4();
        }
        return null;
    }

    private static System.Net.IPAddress? FindActiveAdapterIPv4()
    {
        try
        {
            foreach (var netInterface in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (!IsEligibleLanInterface(netInterface)) continue;
                var candidate = FirstLanUnicastIPv4(netInterface);
                if (candidate != null) return candidate;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FindActiveAdapterIPv4 failed: {ex.Message}");
        }
        return null;
    }

    private static bool IsEligibleLanInterface(System.Net.NetworkInformation.NetworkInterface netInterface) =>
        netInterface.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up &&
        (netInterface.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 ||
         netInterface.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet);

    private static System.Net.IPAddress? FirstLanUnicastIPv4(System.Net.NetworkInformation.NetworkInterface netInterface)
    {
        foreach (var address in netInterface.GetIPProperties().UnicastAddresses.Select(ip => ip.Address))
        {
            if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork) continue;
            string ipStr = address.ToString();
            if (!ipStr.StartsWith("127.", StringComparison.Ordinal) && !ipStr.StartsWith("169.254", StringComparison.Ordinal))
            {
                return address;
            }
        }
        return null;
    }

    private bool ValidateSingerToken(string singerName, string sessionToken)
    {
        if (string.IsNullOrWhiteSpace(singerName)) return false;
        if (string.IsNullOrWhiteSpace(sessionToken)) return false;

        var normalizedName = singerName.Trim();
        if (normalizedName.Equals("Anonymous", StringComparison.OrdinalIgnoreCase) ||
            normalizedName.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return true; // Anonymous requests are allowed without token claim
        }

        var now = DateTime.UtcNow;
        var claim = _singerTokens.AddOrUpdate(
            normalizedName,
            _ => new TokenClaim(sessionToken, now + TokenClaimTtl),
            (_, existing) =>
            {
                // The previous claim went stale (device idle/closed past the TTL) - let this
                // device claim the name fresh instead of being locked out forever.
                if (existing.ExpiresAtUtc <= now) return new TokenClaim(sessionToken, now + TokenClaimTtl);
                // Same device continuing to use the name: slide the expiry forward.
                if (existing.Token == sessionToken) return existing with { ExpiresAtUtc = now + TokenClaimTtl };
                // A different, still-active device already holds this name.
                return existing;
            });

        return claim.Token == sessionToken;
    }

    /// <summary>Read-only lookup of a name's current claim token, ignoring stale (expired) claims. Does not renew the claim.</summary>
    private string? GetActiveOwnerToken(string singerName)
    {
        if (_singerTokens.TryGetValue(singerName, out var claim) && claim.ExpiresAtUtc > DateTime.UtcNow)
        {
            return claim.Token;
        }
        return null;
    }

    private string GetCurrentPerformanceKey()
    {
        return $"{_karaoke.NowSingingName}:{_karaoke.NowSingingSong}";
    }

    /// <summary>Payload for POST /api/requests from the singer mobile portal.</summary>
    public record MobileRequestDto(string? SingerName, string? Title, string? Artist, string? Source, string? Key, string? Notes, string? RequestType);

    public record MobileRatingDto(string? SingerName, int Rating);

    public record ScaryokeSpinDto(string? SingerName);

    public record MobileJoinDto(string? SingerName);

    public record KioskRequestDto(string? Name, string? Song, string? Artist, string? RequestType, string? DuetPartner, string? Key, string? Notes);

    public record SingerLoginDto(string? Name, string? Pin);

    public record SingerProfileDto(string? Name, string? Pin, string? Email, string? AvatarType, string? VocalRange, string? CustomTitle);

    public record SingerAvatarUploadDto(string? Name, string? Pin, string? Image);

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_webApp != null)
        {
            return Task.CompletedTask;
        }

        try
        {
            var builder = WebApplication.CreateBuilder();
            ConfigureHosting(builder);

            _webApp = builder.Build();
            _webApp.UseRateLimiter();

            _rotation.Rotation.CollectionChanged += OnRotationChanged;
            _rotation.RotationStateChanged += OnRotationStateChanged;
            _rotation.SingerPhoneBuzzed += OnSingerPhoneBuzzed;
            _karaoke.PropertyChanged += OnKaraokePropertyChanged;
            _scaryokeWindow.SpinStarted += OnScaryokeSpinStarted;
            _scaryokeWindow.SpinCompleted += OnScaryokeSpinCompleted;
            Lyracist.Core.Helpers.AppSettings.EmojiReactionThemeChanged += OnEmojiReactionThemeChanged;
            Lyracist.Core.Helpers.AppSettings.EnablePatronTurnAlertsChanged += OnEnablePatronTurnAlertsChanged;

            _webApp.MapHub<LyricsHub>("/lyricsHub");

            MapStaticAndPortalRoutes(_webApp);
            MapMobileWriteEndpoints(_webApp);
            MapScaryokeReadEndpoints(_webApp);
            MapDashboardEndpoints(_webApp);

            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            // Start Kestrel in a background task to prevent blocking the WPF UI thread
            _serverTask = Task.Run(async () =>
            {
                try
                {
                    await _webApp.RunAsync();
                }
                catch (OperationCanceledException)
                {
                    // Clean cancellation, safe to ignore
                }
                catch (Exception ex)
                {
                    Lyracist.Shared.Globals.LogError(LogAppName, "Tablet Lyrics Kestrel Server error", ex);
                }
            }, token);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Failed to initialize Tablet Lyrics Server", ex);
        }

        return Task.CompletedTask;
    }

    /// <summary>Kestrel binding, DI registrations, and rate-limiter policy setup for the mobile portal web app.</summary>
    private void ConfigureHosting(WebApplicationBuilder builder)
    {
        // Listen on the configured port only on localhost and the active LAN IP
        builder.WebHost.ConfigureKestrel(options =>
        {
            options.Listen(System.Net.IPAddress.Loopback, Lyracist.Core.Helpers.AppSettings.TabletPort);
            var lanIp = GetLocalLanIp();
            if (lanIp != null)
            {
                options.Listen(lanIp, Lyracist.Core.Helpers.AppSettings.TabletPort);
            }
        });

        // Register SignalR services
        builder.Services.AddSignalR();
        builder.Services.AddSingleton(_requests);
        builder.Services.AddSingleton(_rotation);
        builder.Services.AddSingleton(_library);
        builder.Services.AddSingleton(_occasions);
        builder.Services.AddSingleton(_karaoke);

        // Per-IP rate limiting prevents a single device from flooding the request queue, DB, or catalog search.
        // Write actions use a tighter window; catalog search uses a looser window matching the client's 300ms debounce.
        builder.Services.AddRateLimiter(rateLimiterOptions =>
        {
            rateLimiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            rateLimiterOptions.AddPolicy(MobilePortalWritePolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromSeconds(10),
                        QueueLimit = 0
                    }));

            rateLimiterOptions.AddPolicy(MobilePortalSearchPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 30,
                        Window = TimeSpan.FromSeconds(10),
                        QueueLimit = 0
                    }));
        });

        // Set minimum logging to warning to avoid flooding standard output/debug window
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
    }

    /// <summary>Static TabletClient assets, the /monitor viewer page, and the root singer-portal pages.</summary>
    private void MapStaticAndPortalRoutes(WebApplication app)
    {
        var clientPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TabletClient");
        if (Directory.Exists(clientPath))
        {
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(clientPath),
                RequestPath = "/monitor"
            });

            // Serve index.html directly under /monitor
            app.MapGet("/monitor", async (HttpContext context) =>
            {
                context.Response.ContentType = HtmlContentType;
                await context.Response.SendFileAsync(Path.Combine(clientPath, "index.html"));
            });
        }

        app.MapGet("/", () => Results.Content(GetMobilePortalHtml(), HtmlContentType));
        app.MapGet("/join", () => Results.Content(GetMobilePortalHtml(), HtmlContentType));
        app.MapGet("/request", () => Results.Content(GetMobilePortalHtml(), HtmlContentType));
        app.MapGet("/kiosk", () => Results.Content(GetKioskHtml(), HtmlContentType));
        app.MapGet("/kiosk.html", () => Results.Content(GetKioskHtml(), HtmlContentType));
    }

    /// <summary>The mutating actions a singer's phone can take: join, submit a request, rate a performance, spin the Scaryoke wheel.</summary>
    private void MapMobileWriteEndpoints(WebApplication app)
    {
        app.MapPost("/api/join", HandleJoinRequest).RequireRateLimiting(MobilePortalWritePolicy);
        app.MapPost("/api/requests", HandleMobileSongRequest).RequireRateLimiting(MobilePortalWritePolicy);
        app.MapPost("/api/request", HandleKioskSongRequest).RequireRateLimiting(MobilePortalWritePolicy);
        app.MapPost("/api/rate", HandleRatePerformanceAsync).RequireRateLimiting(MobilePortalWritePolicy);
        app.MapPost("/api/scaryoke/spin", HandleScaryokeSpin).RequireRateLimiting(MobilePortalWritePolicy);
    }

    private IResult HandleJoinRequest(MobileJoinDto dto, HttpContext context)
    {
        var sessionToken = context.Request.Headers[SessionTokenHeader].ToString();
        if (string.IsNullOrWhiteSpace(dto.SingerName))
        {
            return Results.BadRequest(new { error = "Name is required." });
        }
        if (ExceedsLength(dto.SingerName, MaxNameLength))
        {
            return Results.BadRequest(new { error = $"Name must be {MaxNameLength} characters or fewer." });
        }
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Results.BadRequest(new { error = SessionTokenRequiredMessage });
        }

        return ValidateSingerToken(dto.SingerName, sessionToken)
            ? Results.Ok(new { success = true })
            : Results.Conflict(new { error = "This name has already been claimed by another device." });
    }

    private IResult HandleMobileSongRequest(MobileRequestDto dto, HttpContext context)
    {
        var sessionToken = context.Request.Headers[SessionTokenHeader].ToString();
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Results.BadRequest(new { error = SessionTokenRequiredMessage });
        }
        if (!ValidateSingerToken(dto.SingerName ?? "Anonymous", sessionToken))
        {
            return Results.Conflict(new { error = "This name has already been claimed by another device." });
        }
        if (string.IsNullOrWhiteSpace(dto.Title))
        {
            return Results.BadRequest(new { error = "Title is required." });
        }
        if (HasOversizedMobileRequestField(dto))
        {
            return Results.BadRequest(new { error = "One or more fields exceed the maximum allowed length." });
        }

        var policyError = CheckSubmissionPolicies(dto.Title, dto.Artist);
        if (policyError != null) return policyError;

        var request = _requests.AddRequest(
            dto.SingerName ?? "Anonymous",
            dto.Title,
            dto.Artist ?? string.Empty,
            dto.Source ?? "Portal",
            dto.RequestType ?? "Karaoke",
            dto.Key ?? "0",
            dto.Notes ?? string.Empty);

        TryAutoAcceptSubmittedRequest(request, "karaoke");
        return Results.Ok(request);
    }

    private static bool HasOversizedMobileRequestField(MobileRequestDto dto) =>
        ExceedsLength(dto.SingerName, MaxNameLength) ||
        ExceedsLength(dto.Title, MaxTitleOrArtistLength) ||
        ExceedsLength(dto.Artist, MaxTitleOrArtistLength) ||
        ExceedsLength(dto.Notes, MaxNotesLength) ||
        ExceedsLength(dto.Source, MaxShortFieldLength) ||
        ExceedsLength(dto.Key, MaxShortFieldLength) ||
        ExceedsLength(dto.RequestType, MaxShortFieldLength);

    private IResult HandleKioskSongRequest(KioskRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return Results.BadRequest(new { error = "Name is required." });
        }
        if (string.IsNullOrWhiteSpace(dto.Song))
        {
            return Results.BadRequest(new { error = "Song title is required." });
        }
        if (HasOversizedKioskRequestField(dto))
        {
            return Results.BadRequest(new { error = "One or more fields exceed the maximum allowed length." });
        }

        var policyError = CheckSubmissionPolicies(dto.Song, dto.Artist);
        if (policyError != null) return policyError;

        string notes = !string.IsNullOrWhiteSpace(dto.DuetPartner) && dto.DuetPartner != "None"
            ? $"Duet with {dto.DuetPartner}"
            : (dto.Notes ?? string.Empty);

        var request = _requests.AddRequest(
            dto.Name,
            dto.Song,
            dto.Artist ?? string.Empty,
            "Kiosk",
            dto.RequestType ?? "Karaoke",
            dto.Key ?? "0",
            notes);

        TryAutoAcceptSubmittedRequest(request, "kiosk");
        return Results.Ok(new { success = true, request });
    }

    private static bool HasOversizedKioskRequestField(KioskRequestDto dto) =>
        ExceedsLength(dto.Name, MaxNameLength) ||
        ExceedsLength(dto.DuetPartner, MaxNameLength) ||
        ExceedsLength(dto.Song, MaxTitleOrArtistLength) ||
        ExceedsLength(dto.Artist, MaxTitleOrArtistLength) ||
        ExceedsLength(dto.Notes, MaxNotesLength) ||
        ExceedsLength(dto.Key, MaxShortFieldLength) ||
        ExceedsLength(dto.RequestType, MaxShortFieldLength);

    private IResult? CheckSubmissionPolicies(string title, string? artist)
    {
        if (!Lyracist.Core.Helpers.AppSettings.IsRequestSubmissionAllowed(out string scheduleReason))
        {
            return Results.BadRequest(new { error = scheduleReason });
        }

        if (Lyracist.Core.Helpers.AppSettings.BlockDuplicateSongsInSession &&
            _rotation.IsSongInCurrentSession(title, artist ?? string.Empty))
        {
            return Results.BadRequest(new { error = $"\"{title}\" has already been performed or queued in this session. Duplicate songs are blocked by the DJ." });
        }

        return null;
    }

    private void TryAutoAcceptSubmittedRequest(RequestInfo request, string originLabel)
    {
        if (!Lyracist.Core.Helpers.AppSettings.AutoAcceptRequests) return;

        // Mirrors RequestsViewModel.Approve(): Music requests move to Approved,
        // Karaoke requests queue straight into rotation on the UI dispatcher thread.
        if (request.RequestType == "Music")
        {
            _requests.Approve(request.Id);
            request.Status = RequestStatuses.Approved;
            return;
        }

        bool queued = false;
        Exception? queueError = null;
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            try
            {
                _rotation.AddSinger(request.SingerName, request.Title, request.Artist, request.Key, request.Notes, request.Source);
                _requests.MarkQueued(request.Id);
                queued = true;
            }
            catch (Exception ex)
            {
                queueError = ex;
            }
        });

        if (queued)
        {
            request.Status = RequestStatuses.Queued;
        }
        else
        {
            Lyracist.Shared.Globals.LogError(LogAppName, $"Failed to auto-accept {originLabel} request into rotation", queueError!);
        }
    }

    private async Task<IResult> HandleRatePerformanceAsync(MobileRatingDto dto, HttpContext context)
    {
        var validationError = ValidateRatingRequest(dto, context, out string sessionToken);
        if (validationError != null) return validationError;

        try
        {
            var (singerFound, newScore, newRatingCount, newAvgRating) = await ApplySingerRatingAsync(dto.SingerName!, dto.Rating, sessionToken);
            if (!singerFound)
            {
                return Results.NotFound(new { error = "Singer not found." });
            }

            UpdateActiveSingerRatingOnDispatcher(dto.SingerName!, newScore, newAvgRating, newRatingCount);
            _ = BroadcastActiveSingerAsync();

            return Results.Ok(new { success = true, score = newScore, avgRating = newAvgRating });
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Failed to save rating from /api/rate", ex);
            return Results.Problem("Failed to save rating.", statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private IResult? ValidateRatingRequest(MobileRatingDto dto, HttpContext context, out string sessionToken)
    {
        sessionToken = context.Request.Headers[SessionTokenHeader].ToString();
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Results.BadRequest(new { error = SessionTokenRequiredMessage });
        }
        if (string.IsNullOrWhiteSpace(dto.SingerName) || dto.SingerName == "None")
        {
            return Results.BadRequest(new { error = SingerNameRequiredMessage });
        }
        if (ExceedsLength(dto.SingerName, MaxNameLength))
        {
            return Results.BadRequest(new { error = $"Name must be {MaxNameLength} characters or fewer." });
        }
        if (dto.Rating < 1 || dto.Rating > 5)
        {
            return Results.BadRequest(new { error = "Rating must be between 1 and 5." });
        }

        var ratingOwnerToken = GetActiveOwnerToken(dto.SingerName);
        if (ratingOwnerToken != null && ratingOwnerToken == sessionToken)
        {
            return Results.BadRequest(new { error = "You cannot rate your own performance." });
        }

        string perfKey = GetCurrentPerformanceKey();
        if (perfKey != _lastRatedPerformanceKey)
        {
            _ratedTokens.Clear();
            _lastRatedPerformanceKey = perfKey;
        }

        return _ratedTokens.ContainsKey(sessionToken)
            ? Results.BadRequest(new { error = "You have already rated this performance." })
            : null;
    }

    private async Task<(bool Found, int Score, int Count, double Average)> ApplySingerRatingAsync(string singerName, int rating, string sessionToken)
    {
        await _ratingLock.WaitAsync();
        try
        {
            await using var dbContext = new Lyracist.Data.LyracistDbContext();
            var dbSinger = await dbContext.Singers.FirstOrDefaultAsync(s => s.Name == singerName);
            if (dbSinger == null)
            {
                return (false, 0, 0, 0);
            }

            _ratedTokens[sessionToken] = 0;

            dbSinger.Score += rating * 10;
            int totalPoints = dbSinger.RatingPoints + rating;
            int newCount = dbSinger.RatingCount + 1;
            dbSinger.RatingPoints = totalPoints;
            dbSinger.RatingCount = newCount;
            dbSinger.AverageRating = Math.Round((double)totalPoints / newCount, 1);

            dbContext.Singers.Update(dbSinger);
            await dbContext.SaveChangesAsync();

            return (true, dbSinger.Score, dbSinger.RatingCount, dbSinger.AverageRating);
        }
        finally
        {
            _ratingLock.Release();
        }
    }

    private void UpdateActiveSingerRatingOnDispatcher(string singerName, int newScore, double newAvgRating, int newRatingCount)
    {
        _ = System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                var activeSinger = _rotation.Rotation.FirstOrDefault(s => s.Name.Equals(singerName, StringComparison.OrdinalIgnoreCase));
                if (activeSinger != null)
                {
                    activeSinger.Score = newScore;
                    activeSinger.AverageRating = newAvgRating;
                    activeSinger.RatingCount = newRatingCount;
                }
                _rotation.NotifyRotationReordered();
            }
            catch (Exception ex)
            {
                Lyracist.Shared.Globals.LogError(LogAppName, "Failed to update rotation memory model on dispatcher thread", ex);
            }
        }));
    }

    private IResult HandleScaryokeSpin(ScaryokeSpinDto? dto, HttpContext context)
    {
        var sessionToken = context.Request.Headers[SessionTokenHeader].ToString();
        if (string.IsNullOrWhiteSpace(sessionToken))
        {
            return Results.BadRequest(new { error = SessionTokenRequiredMessage });
        }
        if (!_karaoke.IsScaryokeMode)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        bool isCurrentPerformer =
            !string.IsNullOrWhiteSpace(dto?.SingerName) &&
            !_karaoke.NowSingingName.Equals("None", StringComparison.OrdinalIgnoreCase) &&
            _karaoke.NowSingingName.Equals(dto!.SingerName, StringComparison.OrdinalIgnoreCase);

        if (!isCurrentPerformer)
        {
            return Results.Json(new { error = "Only the current performer can spin the wheel." }, statusCode: StatusCodes.Status403Forbidden);
        }

        var performerOwnerToken = dto?.SingerName != null ? GetActiveOwnerToken(dto.SingerName) : null;
        if (performerOwnerToken != null && performerOwnerToken != sessionToken)
        {
            return Results.Json(new { error = "Session token does not match the performer." }, statusCode: StatusCodes.Status403Forbidden);
        }

        System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
        {
            var wheel = App.AppHost.Services.GetRequiredService<Lyracist.Windows.ScaryokeWindow>();
            wheel.RebuildWheel();
            wheel.Show();
            wheel.Activate();
            wheel.Spin();
        }));
        return Results.Ok(new { success = true });
    }

    /// <summary>Read-only Scaryoke status/categories, gated behind whether the host has Scaryoke Mode on.</summary>
    private void MapScaryokeReadEndpoints(WebApplication app)
    {
        app.MapGet("/api/scaryoke/enabled", () => Results.Json(new
        {
            enabled = _karaoke.IsScaryokeMode,
            emojiReactionTheme = Lyracist.Core.Helpers.AppSettings.EmojiReactionTheme,
            enablePatronTurnAlerts = Lyracist.Core.Helpers.AppSettings.EnablePatronTurnAlerts,
            recentBuzzEvents = GetRecentBuzzEventsSnapshot()
        }));

        app.MapGet("/api/scaryoke/categories", () =>
        {
            if (!_karaoke.IsScaryokeMode)
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }
            return Results.Json(_scaryokeWindow.ViewModel.WheelSegments);
        });
    }

    /// <summary>Read-only endpoints for the tablet monitor/dashboard: pending requests, logs, the live queue, catalog search.</summary>
    private void MapDashboardEndpoints(WebApplication app)
    {
        app.MapGet("/api/requests", () => Results.Json(_requests.GetPending()));
        app.MapGet("/api/logs", HandleGetLogs);
        app.MapGet("/api/queue", () => Results.Json(BuildQueuePayload()));
        app.MapGet("/api/rotation", () => Results.Json(BuildQueuePayload()));
        app.MapPost("/api/singer/login", HandleSingerLoginAsync);
        app.MapPost("/api/singer/profile", HandleSingerProfileUpdateAsync);
        app.MapPost("/api/singer/avatar/upload", HandleSingerAvatarUploadAsync);
        app.MapGet("/api/singer/avatar", HandleGetSingerAvatarAsync);
        app.MapGet("/api/catalog", HandleCatalogSearchAsync).RequireRateLimiting(MobilePortalSearchPolicy);
    }

    private static IResult HandleGetLogs(HttpContext context)
    {
        var remoteIp = context.Connection.RemoteIpAddress;
        if (remoteIp != null && !System.Net.IPAddress.IsLoopback(remoteIp))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var list = new List<string>();
            string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");

            string appLogPath = Path.Combine(logDir, "app.log");
            if (File.Exists(appLogPath))
            {
                list.Add("=== App Log ===");
                list.AddRange(File.ReadLines(appLogPath).TakeLast(50));
            }

            string errPath = Path.Combine(logDir, $"err_{DateTime.Now:MMMdd}.log");
            if (File.Exists(errPath))
            {
                list.Add(string.Empty);
                list.Add("=== Error Log ===");
                list.AddRange(File.ReadLines(errPath).TakeLast(50));
            }

            return Results.Ok(list);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Failed to read logs for /api/logs", ex);
            return Results.Problem("Failed to read logs.", statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private static object BuildSingerSummary(Lyracist.Data.Models.Singer dbSinger) => new
    {
        name = dbSinger.Name,
        avatarType = dbSinger.AvatarType,
        avatarSource = dbSinger.AvatarSource,
        email = dbSinger.Email,
        vocalRange = dbSinger.VocalRange,
        customTitle = dbSinger.CustomTitle
    };

    private static async Task<IResult> HandleSingerLoginAsync(SingerLoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return Results.BadRequest(new { error = SingerNameRequiredMessage });
        }

        string name = Lyracist.Shared.NameFormatting.ProperCase(dto.Name.Trim());
        string pin = dto.Pin?.Trim() ?? string.Empty;

        await using var context = new Lyracist.Data.LyracistDbContext();
        var dbSinger = await context.Singers.FirstOrDefaultAsync(s => EF.Functions.Collate(s.Name, NoCaseCollation) == name);
        if (dbSinger == null)
        {
            dbSinger = new Lyracist.Data.Models.Singer
            {
                Name = name,
                PinCode = pin,
                AvatarType = "None",
                AvatarSource = string.Empty
            };
            context.Singers.Add(dbSinger);
            await context.SaveChangesAsync();

            return Results.Ok(new { success = true, registered = true, singer = BuildSingerSummary(dbSinger) });
        }

        if (string.IsNullOrEmpty(dbSinger.PinCode))
        {
            dbSinger.PinCode = pin;
            await context.SaveChangesAsync();

            return Results.Ok(new { success = true, claimed = true, singer = BuildSingerSummary(dbSinger) });
        }

        return dbSinger.PinCode == pin
            ? Results.Ok(new { success = true, singer = BuildSingerSummary(dbSinger) })
            : Results.Json(new { error = "Invalid PIN for this singer profile." }, statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> HandleSingerProfileUpdateAsync(SingerProfileDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return Results.BadRequest(new { error = SingerNameRequiredMessage });
        }

        string name = Lyracist.Shared.NameFormatting.ProperCase(dto.Name.Trim());
        string pin = dto.Pin?.Trim() ?? string.Empty;

        await using var context = new Lyracist.Data.LyracistDbContext();
        var dbSinger = await context.Singers.FirstOrDefaultAsync(s => EF.Functions.Collate(s.Name, NoCaseCollation) == name);
        if (dbSinger == null || dbSinger.PinCode != pin)
        {
            return Results.Json(new { error = "Unauthorized profile update." }, statusCode: StatusCodes.Status401Unauthorized);
        }

        dbSinger.Email = dto.Email?.Trim() ?? string.Empty;
        dbSinger.AvatarType = string.IsNullOrWhiteSpace(dto.AvatarType) ? "None" : dto.AvatarType.Trim();
        dbSinger.VocalRange = dto.VocalRange?.Trim() ?? string.Empty;
        dbSinger.CustomTitle = dto.CustomTitle?.Trim() ?? string.Empty;
        if (dbSinger.AvatarType == "Gravatar")
        {
            byte[] inputBytes = System.Text.Encoding.UTF8.GetBytes(dbSinger.Email.ToLowerInvariant());
            byte[] hashBytes = System.Security.Cryptography.MD5.HashData(inputBytes);
            dbSinger.AvatarSource = Convert.ToHexStringLower(hashBytes);
        }

        await context.SaveChangesAsync();
        return Results.Ok(new { success = true });
    }

    private static async Task<IResult> HandleSingerAvatarUploadAsync(SingerAvatarUploadDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return Results.BadRequest(new { error = SingerNameRequiredMessage });
        }

        string name = Lyracist.Shared.NameFormatting.ProperCase(dto.Name.Trim());
        string pin = dto.Pin?.Trim() ?? string.Empty;
        string imageBase64 = dto.Image ?? string.Empty;

        await using var context = new Lyracist.Data.LyracistDbContext();
        var dbSinger = await context.Singers.FirstOrDefaultAsync(s => EF.Functions.Collate(s.Name, NoCaseCollation) == name);
        if (dbSinger == null || dbSinger.PinCode != pin)
        {
            return Results.Json(new { error = "Unauthorized avatar upload." }, statusCode: StatusCodes.Status401Unauthorized);
        }
        if (string.IsNullOrEmpty(imageBase64))
        {
            return Results.BadRequest(new { error = "No image data provided." });
        }

        byte[]? imgBytes = TryDecodeAvatarBytes(imageBase64);
        if (imgBytes == null)
        {
            return Results.BadRequest(new { error = "Invalid base64 image data." });
        }
        if (imgBytes.Length > 2 * 1024 * 1024 || !LooksLikeImage(imgBytes))
        {
            return Results.BadRequest(new { error = "Invalid or oversized image (max 2MB)." });
        }

        string avatarsDir = Lyracist.Shared.Globals.AvatarsDir;
        Directory.CreateDirectory(avatarsDir);
        string fileName = $"avatar_{Guid.NewGuid():N}.jpg";
        byte[] normalizedBytes = Lyracist.Shared.AvatarImageHelper.NormalizeImageBytes(imgBytes);
        await File.WriteAllBytesAsync(Path.Combine(avatarsDir, fileName), normalizedBytes);

        dbSinger.AvatarType = "Uploaded";
        dbSinger.AvatarSource = fileName;
        await context.SaveChangesAsync();

        return Results.Ok(new { success = true, avatarSource = fileName });
    }

    private static byte[]? TryDecodeAvatarBytes(string imageBase64)
    {
        int commaIndex = imageBase64.IndexOf(',');
        string payload = commaIndex >= 0 ? imageBase64[(commaIndex + 1)..] : imageBase64;
        try
        {
            return Convert.FromBase64String(payload);
        }
        catch
        {
            return null;
        }
    }

    private static async Task<IResult> HandleGetSingerAvatarAsync(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Results.NotFound();
        }

        string singerName = name.Trim();
        await using var context = new Lyracist.Data.LyracistDbContext();
        var dbSinger = await context.Singers.FirstOrDefaultAsync(s => EF.Functions.Collate(s.Name, NoCaseCollation) == singerName);
        if (dbSinger == null || string.IsNullOrEmpty(dbSinger.AvatarSource))
        {
            return Results.NotFound();
        }

        if (dbSinger.AvatarType == "Uploaded")
        {
            string? safePath = ResolveAvatarPath(Lyracist.Shared.Globals.AvatarsDir, dbSinger.AvatarSource);
            if (safePath != null && File.Exists(safePath))
            {
                byte[] bytes = await File.ReadAllBytesAsync(safePath);
                return Results.File(bytes, "image/jpeg");
            }
        }
        else if (dbSinger.AvatarType == "Gravatar")
        {
            return Results.Redirect($"https://www.gravatar.com/avatar/{dbSinger.AvatarSource}?d=mp&s=150");
        }

        return Results.NotFound();
    }

    private static async Task<IResult> HandleCatalogSearchAsync(string? query, string? scope, ILibraryService library, IOccasionService occasions)
    {
        var list = new List<object>();

        if (string.Equals(scope, "music", StringComparison.OrdinalIgnoreCase))
        {
            var musicMatch = library.GetBackgroundMusicSongs();
            if (!string.IsNullOrWhiteSpace(query))
            {
                musicMatch = musicMatch.Where(s =>
                    s.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    s.Artist.Contains(query, StringComparison.OrdinalIgnoreCase));
            }
            foreach (var song in musicMatch.Take(50))
            {
                list.Add(new { title = song.Title, artist = song.Artist, source = "Local" });
            }

            return Results.Json(list.Take(50));
        }

        var localMatch = await library.SearchAsync(query ?? "");
        foreach (var song in localMatch.Take(30))
        {
            list.Add(new { title = song.Title, artist = song.Artist, source = "Local" });
        }

        AppendMatchingOccasionNodes(occasions.GetMenuTree(), query, list);
        return Results.Json(list.Take(50));
    }

    private static void AppendMatchingOccasionNodes(IEnumerable<OccasionNode> nodes, string? query, List<object> results)
    {
        foreach (var node in nodes)
        {
            if (node.IsItem && (string.IsNullOrEmpty(query) || node.Name.Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                results.Add(new { title = node.Name, artist = "Special Occasion", source = "Occasion" });
            }
            if (node.Children.Count > 0)
            {
                AppendMatchingOccasionNodes(node.Children, query, results);
            }
        }
    }

    public sealed record QueueEntryPayload(
        string name,
        string partner,
        string duetPartnerName,
        string song,
        string songTitle,
        string artist,
        string key,
        string source,
        bool isCurrent,
        bool isNext,
        bool isRotationStart,
        bool isPaused,
        bool isSkipped,
        bool isSpecial,
        bool isInactive,
        bool isMusic,
        int completedCount,
        int estimatedWaitMinutes);

    /// <summary>Shared projection used by both the /api/queue poll and the QueueUpdated SignalR broadcast.</summary>
    private List<QueueEntryPayload> BuildQueuePayload()
    {
        return _rotation.Rotation.Select(s => new QueueEntryPayload(
            s.Name,
            s.DuetPartnerName,
            s.DuetPartnerName,
            s.SongTitle,
            s.SongTitle,
            s.Artist,
            s.Key,
            s.Source,
            s.IsCurrent,
            s.IsNext,
            s.IsRotationStart,
            s.IsPaused,
            s.IsSkipped,
            s.IsSpecial,
            s.IsInactive,
            s.IsMusic,
            s.CompletedCount,
            s.EstimatedWaitMinutes)).ToList();
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        _rotation.Rotation.CollectionChanged -= OnRotationChanged;
        _rotation.RotationStateChanged -= OnRotationStateChanged;
        _rotation.SingerPhoneBuzzed -= OnSingerPhoneBuzzed;
        _karaoke.PropertyChanged -= OnKaraokePropertyChanged;
        _scaryokeWindow.SpinStarted -= OnScaryokeSpinStarted;
        _scaryokeWindow.SpinCompleted -= OnScaryokeSpinCompleted;
        Lyracist.Core.Helpers.AppSettings.EmojiReactionThemeChanged -= OnEmojiReactionThemeChanged;
        Lyracist.Core.Helpers.AppSettings.EnablePatronTurnAlertsChanged -= OnEnablePatronTurnAlertsChanged;

        if (_cts != null)
        {
            await _cts.CancelAsync();
            _cts.Dispose();
            _cts = null;
        }

        if (_webApp != null)
        {
            try
            {
                await _webApp.StopAsync(cancellationToken);
                await _webApp.DisposeAsync();
            }
            catch (Exception ex)
            {
                Lyracist.Shared.Globals.LogError(LogAppName, "Error during Tablet Lyrics Server cleanup", ex);
            }
            finally
            {
                _webApp = null;
            }
        }

        if (_serverTask != null)
        {
            try
            {
                await _serverTask;
            }
            catch
            {
                // Ignore background thread exceptions on exit
            }
            finally
            {
                _serverTask = null;
            }
        }
    }

    private static string? _mobilePortalHtml;

    private static string GetMobilePortalHtml()
    {
        if (_mobilePortalHtml == null)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TabletClient", "mobile.html");
            if (File.Exists(path))
            {
                _mobilePortalHtml = File.ReadAllText(path);
            }
            else
            {
                _mobilePortalHtml = "<h1>Mobile Portal file not found.</h1>";
            }
        }
        return _mobilePortalHtml;
    }

    private static string? _kioskHtml;

    private static string GetKioskHtml()
    {
        if (_kioskHtml == null)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TabletClient", "kiosk.html");
            if (File.Exists(path))
            {
                _kioskHtml = File.ReadAllText(path);
            }
            else
            {
                _kioskHtml = "<h1>Kiosk file not found.</h1>";
            }
        }
        return _kioskHtml;
    }

    private void OnRotationChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        _ = BroadcastQueueAsync();
    }

    private void OnRotationStateChanged()
    {
        _ = BroadcastQueueAsync();
    }

    private void OnSingerPhoneBuzzed(Singer singer)
    {
        RecordAndBroadcastSingerBuzz(singer);
    }

    private void OnEnablePatronTurnAlertsChanged(bool enabled)
    {
        _ = BroadcastTurnAlertsSettingAsync(enabled);
    }

    private PatronBuzzEventDto[] GetRecentBuzzEventsSnapshot()
    {
        if (!Lyracist.Core.Helpers.AppSettings.EnablePatronTurnAlerts)
        {
            return [];
        }

        var cutoff = DateTime.UtcNow.AddSeconds(-15);
        lock (_buzzEventsLock)
        {
            _recentBuzzEvents.RemoveAll(x => x.CreatedUtc < cutoff);
            return _recentBuzzEvents.Select(x => x.Event).ToArray();
        }
    }

    private static string ResolveSingerBuzzLevel(Singer singer)
    {
        if (singer.IsCurrent) return "now";
        if (singer.IsNext) return "next";
        return "call";
    }

    private void RecordAndBroadcastSingerBuzz(Singer singer)
    {
        string level = ResolveSingerBuzzLevel(singer);
        var buzzEvent = new PatronBuzzEventDto(
            Guid.NewGuid().ToString("N"),
            singer.Name ?? string.Empty,
            singer.DuetPartnerName ?? string.Empty,
            singer.SongTitle ?? string.Empty,
            singer.Artist ?? string.Empty,
            level);

        var now = DateTime.UtcNow;
        lock (_buzzEventsLock)
        {
            _recentBuzzEvents.RemoveAll(x => (now - x.CreatedUtc).TotalSeconds > 15);
            _recentBuzzEvents.Add((now, buzzEvent));
        }

        _ = BroadcastSingerBuzzAsync(buzzEvent);
    }

    private async Task BroadcastSingerBuzzAsync(PatronBuzzEventDto buzzEvent)
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("PatronBuzzAlert", new
            {
                id = buzzEvent.Id,
                singerName = buzzEvent.SingerName,
                duetPartnerName = buzzEvent.DuetPartnerName,
                song = buzzEvent.Song,
                artist = buzzEvent.Artist,
                level = buzzEvent.Level
            });
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting patron buzz alert", ex);
        }
    }

    private async Task BroadcastTurnAlertsSettingAsync(bool enabled)
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("PatronTurnAlertsSettingChanged", enabled);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting turn alerts setting", ex);
        }
    }

    private void OnKaraokePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KaraokeViewModel.NowSingingName) ||
            e.PropertyName == nameof(KaraokeViewModel.NowSingingSong) ||
            e.PropertyName == nameof(KaraokeViewModel.IsPlaying))
        {
            _ = BroadcastActiveSingerAsync();
        }
        else if (e.PropertyName == nameof(KaraokeViewModel.NextUpName) ||
                 e.PropertyName == nameof(KaraokeViewModel.NextUpSong))
        {
            _ = BroadcastNextSingerAsync();
        }
        else if (e.PropertyName == nameof(KaraokeViewModel.IsScaryokeMode))
        {
            _ = BroadcastScaryokeAvailabilityAsync();
        }
    }

    private async Task BroadcastScaryokeAvailabilityAsync()
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("ScaryokeAvailabilityChanged", new { enabled = _karaoke.IsScaryokeMode });
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting scaryoke availability", ex);
        }
    }

    private async Task BroadcastQueueAsync()
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("QueueUpdated", BuildQueuePayload());
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting queue", ex);
        }
    }

    private async Task BroadcastActiveSingerAsync()
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            double avgRating = 0.0;
            var activeSinger = _rotation.Rotation.FirstOrDefault(s => s.Name.Equals(_karaoke.NowSingingName, StringComparison.OrdinalIgnoreCase));
            if (activeSinger != null)
            {
                avgRating = activeSinger.AverageRating;
            }

            await hubContext.Clients.All.SendAsync("ActiveSingerUpdated", new
            {
                name = _karaoke.NowSingingName,
                song = _karaoke.NowSingingSong,
                isPlaying = _karaoke.IsPlaying,
                avgRating = avgRating,
                isRatingSystemEnabled = Lyracist.Core.Helpers.AppSettings.IsRatingSystemEnabled,
                ratingSymbol = Lyracist.Core.Helpers.AppSettings.ActiveRatingIconSymbol,
                emojiReactionTheme = Lyracist.Core.Helpers.AppSettings.EmojiReactionTheme,
                enablePatronTurnAlerts = Lyracist.Core.Helpers.AppSettings.EnablePatronTurnAlerts
            });
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting active singer", ex);
        }
    }

    private void OnEmojiReactionThemeChanged(string themeKey)
    {
        _ = BroadcastEmojiThemeAsync(themeKey);
    }

    private async Task BroadcastEmojiThemeAsync(string themeKey)
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("EmojiThemeUpdated", themeKey);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting emoji theme", ex);
        }
    }

    private async Task BroadcastNextSingerAsync()
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("NextSingerUpdated", new
            {
                name = _karaoke.NextUpName,
                song = _karaoke.NextUpSong
            });
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting next singer", ex);
        }
    }

    public void LoadSong(string songTitle, string artist)
    {
        _ = BroadcastActiveSingerAsync();
    }

    public void LoadSong(Singer singer)
    {
        _ = BroadcastActiveSingerAsync();
    }

    public async Task BroadcastLyricsAsync(LyricsMessage message)
    {
        if (_webApp == null) return;

        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("LyricsUpdated", message);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting lyrics", ex);
        }
    }

    private void OnScaryokeSpinStarted(object? sender, EventArgs e)
    {
        _ = BroadcastScaryokeSpinStartedAsync();
    }

    private void OnScaryokeSpinCompleted(object? sender, string category)
    {
        _ = BroadcastScaryokeSpinCompletedAsync(category);
    }

    private async Task BroadcastScaryokeSpinStartedAsync()
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            double finalAngle = _scaryokeWindow.TargetAngle % 360;
            var categories = _scaryokeWindow.ViewModel.WheelSegments;
            await hubContext.Clients.All.SendAsync("ScaryokeSpinStarted", finalAngle, categories);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting scaryoke spin start", ex);
        }
    }

    private async Task BroadcastScaryokeSpinCompletedAsync(string category)
    {
        if (_webApp == null) return;
        try
        {
            var hubContext = _webApp.Services.GetRequiredService<IHubContext<LyricsHub>>();
            await hubContext.Clients.All.SendAsync("ScaryokeSpinCompleted", category);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError(LogAppName, "Error broadcasting scaryoke spin complete", ex);
        }
    }

    private static bool LooksLikeImage(byte[] bytes)
    {
        if (bytes.Length < 4) return false;
        // JPEG (FF D8)
        if (bytes[0] == 0xFF && bytes[1] == 0xD8) return true;
        // PNG (89 50 4E 47)
        if (bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47) return true;
        // GIF (GIF8)
        if (bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46) return true;
        // WebP (RIFF....WEBP)
        if (bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 &&
            bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
        {
            return true;
        }
        return false;
    }

    private static string? ResolveAvatarPath(string avatarsDir, string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || Path.IsPathRooted(fileName)) return null;
        if (fileName.Contains("..") || fileName.Contains('/') || fileName.Contains('\\')) return null;
        string fullPath = Path.GetFullPath(Path.Combine(avatarsDir, fileName));
        string fullAvatarsDir = Path.GetFullPath(avatarsDir);
        if (!fullPath.StartsWith(fullAvatarsDir, StringComparison.OrdinalIgnoreCase)) return null;
        return fullPath;
    }
}