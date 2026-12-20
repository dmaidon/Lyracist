// Edited on Dec 20, 2026 @ 13:10:00 -> Fix removed-player auto-rejoin, thread-safe called snapshot, request timeouts, claim guards, player cap, unique names, better LAN IP pick
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;
using PubBingo.Models;
using QRCoder;

namespace PubBingo.Services;

public sealed class BingoPlayerSession
{
    public string PlayerId { get; init; } = Guid.NewGuid().ToString("N")[..12];
    public string DisplayName { get; set; } = "Player";
    private int[] _cardNumbers = [];
    private int _cardRev;
    public int[] CardNumbers { get => _cardNumbers; set { _cardNumbers = value; Interlocked.Increment(ref _cardRev); } }
    public int CardRev => Volatile.Read(ref _cardRev);

    // Cached evaluation, valid while engine version / card / free-space setting are unchanged.
    public BingoCardCheckResult? CachedEval { get; internal set; }
    internal int EvalEngineVersion = -1;
    internal int EvalCardRev = -1;
    internal bool EvalFreeWild;
    public DateTime JoinedUtc { get; init; } = DateTime.UtcNow;
    public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastClaimUtc { get; set; } = DateTime.MinValue;
    public bool IsVerifiedWinner { get; set; }
    public int[] WinningLineIndices { get; set; } = [];
    public string StatusNote { get; set; } = "Playing";
    public int MatchedCount { get; set; }
    public int SquaresAway { get; set; } = BingoCardService.UnknownAway;

    /// <summary>True when the phone has talked to the server recently (polls every 2-10s while visible).</summary>
    public bool IsOnline => DateTime.UtcNow - LastSeenUtc < OnlineWindow;
    public static readonly TimeSpan OnlineWindow = TimeSpan.FromSeconds(20);
}

public sealed class BingoClaimEventArgs : EventArgs
{
    public required BingoPlayerSession Player { get; init; }
    public required BingoCardCheckResult Result { get; init; }
}

public sealed class BingoWebServerService : IDisposable
{
    public const int DefaultPort = 5075;
    public const int PortScanCount = 20;
    public const int MaxPlayers = 200;
    private const int MaxHeaderBytes = 16384;
    private const int MaxBodyBytes = 65536;
    private const int MaxConcurrentConnections = 128;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private static readonly byte[] MobileHtmlBytes = Encoding.UTF8.GetBytes(MobileHtmlPage);
    private readonly SemaphoreSlim _connectionGate = new(MaxConcurrentConnections);

    private readonly BingoGameEngine _engine;
    private readonly Func<string> _getPrizeText;
    private readonly Func<string> _getVenueName;
    private readonly ConcurrentDictionary<string, BingoPlayerSession> _players = new(StringComparer.OrdinalIgnoreCase);
    // Ids the host removed. Their phones must NOT silently auto-rejoin on the next poll.
    private readonly ConcurrentDictionary<string, byte> _removedIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _cardSignatures = new(StringComparer.Ordinal);
    private readonly object _cardLock = new();
    private readonly ConcurrentDictionary<string, Queue<DateTime>> _joinAttempts = new();
    private int _saveQueued;

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private int _port = 5075;

    public bool IsRunning { get; private set; }
    public bool IsLanAccessible { get; private set; }
    public string? ServerWarning { get; private set; }
    public int Port => _port;
    public string LocalIpAddress { get; private set; } = "127.0.0.1";
    public string JoinUrl => $"http://{LocalIpAddress}:{_port}/";
    public int PlayerCount => _players.Count;

    /// <summary>Max /api/join requests per remote IP per minute (0 = unlimited).</summary>
    public int JoinRateLimitPerMinute { get; set; } = 20;

    /// <summary>When true, a claim is rejected if the card already won before the most recent ball ("claim on the latest call").</summary>
    public bool StrictWinWindow { get; set; }

    /// <summary>Replace obviously offensive player names with "Player".</summary>
    public bool NameFilterEnabled { get; set; } = true;

    /// <summary>Optional diagnostic sink (e.g. a log file). Never throws into the server.</summary>
    public Action<string>? Log { get; set; }

    /// <summary>Optional JSON file used to restore players/cards after an app or server restart.</summary>
    public string? SessionStorePath { get; set; }

    /// <summary>Minimum time between BINGO claims from the same player.</summary>
    public TimeSpan ClaimCooldown { get; set; } = TimeSpan.FromSeconds(3);

    public event EventHandler? PlayersChanged;
    public event EventHandler<BingoClaimEventArgs>? BingoClaimReceived;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public BingoWebServerService(
        BingoGameEngine engine,
        Func<string> getPrizeText,
        Func<string> getVenueName)
    {
        _engine = engine;
        _getPrizeText = getPrizeText;
        _getVenueName = getVenueName;
        LocalIpAddress = DetectLocalLanIp();
        // Keep the host's player list live as balls are called / claims change.
        _engine.StateChanged += OnEngineStateChanged;
    }

    private void OnEngineStateChanged(object? sender, EventArgs e) => PlayersChanged?.Invoke(this, EventArgs.Empty);

    public IReadOnlyList<BingoPlayerSession> GetPlayersSnapshot()
    {
        RefreshPlayerEvaluations();
        return _players.Values
            .OrderByDescending(p => p.IsVerifiedWinner)
            .ThenBy(p => p.SquaresAway)
            .ThenByDescending(p => p.MatchedCount)
            .ThenBy(p => p.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void Start(int preferredPort = DefaultPort)
    {
        if (IsRunning) return;

        LocalIpAddress = DetectLocalLanIp();
        Exception? lastError = null;
        _listener = null;

        for (int port = preferredPort; port < preferredPort + PortScanCount; port++)
        {
            var listener = new TcpListener(IPAddress.Any, port);
            try
            {
                listener.Start();
                _listener = listener;
                _port = port;
                break;
            }
            catch (SocketException ex)
            {
                listener.Stop();
                lastError = ex;
            }
        }

        if (_listener == null)
        {
            throw new InvalidOperationException($"Could not start Pub Bingo web server: {lastError?.Message}");
        }

        if (LocalIpAddress == "127.0.0.1")
        {
            IsLanAccessible = false;
            ServerWarning = "No Wi-Fi/Ethernet network was detected, so phones cannot reach this PC. Connect to the pub network and restart the server.";
        }
        else
        {
            IsLanAccessible = true;
            ServerWarning = null;
        }

        LoadSessions();
        _cts = new CancellationTokenSource();
        IsRunning = true;
        LogLine($"Server started on {LocalIpAddress}:{_port} (LAN accessible: {IsLanAccessible}).");
        var listenerRef = _listener;
        var token = _cts.Token;
        _ = Task.Run(() => ListenLoopAsync(listenerRef, token));
    }

    public void Stop()
    {
        if (IsRunning) LogLine("Server stopped.");
        IsRunning = false;
        try { _cts?.Cancel(); } catch { }
        try { _listener?.Stop(); } catch { }
        _listener = null;
        _cts?.Dispose();
        _cts = null;
    }

    public void DealFreshCardsToAllPlayers()
    {
        lock (_cardLock)
        {
            _cardSignatures.Clear();
            foreach (var player in _players.Values)
            {
                player.CardNumbers = BingoCardService.GenerateUniqueCard(_cardSignatures);
                player.IsVerifiedWinner = false;
                player.WinningLineIndices = [];
                player.MatchedCount = _engine.FreeSpaceWild ? 1 : 0;
                player.StatusNote = "New Card";
            }
        }
        RequestSave();
        PlayersChanged?.Invoke(this, EventArgs.Empty);
    }

    public void RefreshPlayerEvaluations()
    {
        foreach (var player in _players.Values)
            EvaluatePlayer(player);
    }

    /// <summary>Evaluates a player's card, reusing the cached result when nothing relevant has changed.</summary>
    private BingoCardCheckResult EvaluatePlayer(BingoPlayerSession player)
    {
        int version = _engine.Version;
        int cardRev = player.CardRev;
        bool freeWild = _engine.FreeSpaceWild;

        var cached = player.CachedEval;
        if (cached != null && player.EvalEngineVersion == version && player.EvalCardRev == cardRev && player.EvalFreeWild == freeWild)
            return cached;

        var eval = BingoCardService.EvaluateCard(player.CardNumbers, _engine.CalledSnapshot, _engine.CurrentPattern, freeWild);
        ApplyEval(player, eval, version, cardRev, freeWild);
        player.StatusNote = eval.IsWinner ? "BINGO!" : "Playing";
        return eval;
    }

    private static void ApplyEval(BingoPlayerSession player, BingoCardCheckResult eval, int version, int cardRev, bool freeWild)
    {
        player.IsVerifiedWinner = eval.IsWinner;
        player.WinningLineIndices = eval.WinningLineIndices;
        player.MatchedCount = eval.MatchedIndices.Length;
        player.SquaresAway = eval.SquaresAway;
        player.CachedEval = eval;
        player.EvalEngineVersion = version;
        player.EvalCardRev = cardRev;
        player.EvalFreeWild = freeWild;
    }

    public void ClearAllPlayers()
    {
        lock (_cardLock)
        {
            foreach (var id in _players.Keys)
                _removedIds[id] = 0;
            _players.Clear();
            _cardSignatures.Clear();
        }
        RequestSave();
        PlayersChanged?.Invoke(this, EventArgs.Empty);
    }

    public void RemovePlayer(string playerId)
    {
        if (_players.TryRemove(playerId, out _))
        {
            _removedIds[playerId] = 0;
            RequestSave();
            PlayersChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public static BitmapImage? GenerateQrCodeImage(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        var pngQr = new PngByteQRCode(data);
        byte[] bytes = pngQr.GetGraphic(10);

        var image = new BitmapImage();
        using var ms = new MemoryStream(bytes);
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = ms;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private async Task ListenLoopAsync(TcpListener listener, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
            }
            catch
            {
                break;
            }

            // Cap concurrent connections so stalled/abusive sockets can't exhaust the thread pool.
            if (!_connectionGate.Wait(0))
            {
                client.Dispose();
                continue;
            }

            _ = Task.Run(() => HandleClientAsync(client, ct));
        }
    }

    private sealed record HttpRequestInfo(string Method, string Path, string Query, string Body, IReadOnlyDictionary<string, string> Headers);

    private async Task HandleClientAsync(TcpClient client, CancellationToken serverCt)
    {
        try
        {
            await HandleClientCoreAsync(client, serverCt).ConfigureAwait(false);
        }
        finally
        {
            try { _connectionGate.Release(); } catch (ObjectDisposedException) { }
        }
    }

    private async Task HandleClientCoreAsync(TcpClient client, CancellationToken serverCt)
    {
        using (client)
        {
            try
            {
                using var stream = client.GetStream();
                // Async socket reads ignore ReceiveTimeout, so enforce a hard per-request deadline.
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
                cts.CancelAfter(RequestTimeout);
                var ct = cts.Token;

                try
                {
                    var request = await ReadRequestAsync(stream, ct).ConfigureAwait(false);
                    if (request == null)
                    {
                        await WriteJsonAsync(stream, 400, "Bad Request", new { ok = false, message = "Bad request." }, ct).ConfigureAwait(false);
                        return;
                    }

                    var remoteIp = (client.Client.RemoteEndPoint as IPEndPoint)?.Address;
                    await RouteAsync(stream, request, remoteIp, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // timed out or server stopping: just drop the connection
                }
                catch (JsonException)
                {
                    await TryWriteErrorAsync(stream, 400, "Bad Request", "Malformed request.").ConfigureAwait(false);
                }
                catch (IOException)
                {
                    // client went away
                }
                catch (Exception ex)
                {
                    LogLine($"Unhandled request error: {ex}");
                    await TryWriteErrorAsync(stream, 500, "Internal Server Error", "Server error. Please try again.").ConfigureAwait(false);
                }
            }
            catch
            {
                // connection setup failure
            }
        }
    }

    private static async Task TryWriteErrorAsync(NetworkStream stream, int code, string reason, string message)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await WriteJsonAsync(stream, code, reason, new { ok = false, message }, cts.Token).ConfigureAwait(false);
        }
        catch { }
    }

    private static int FindHeaderEnd(byte[] data, int length)
    {
        for (int i = 0; i + 3 < length; i++)
        {
            if (data[i] == '\r' && data[i + 1] == '\n' && data[i + 2] == '\r' && data[i + 3] == '\n')
                return i;
        }
        return -1;
    }

    private static async Task<HttpRequestInfo?> ReadRequestAsync(NetworkStream stream, CancellationToken ct)
    {
        var buffer = new byte[4096];
        using var ms = new MemoryStream();
        int headerEnd = -1;
        while (headerEnd < 0)
        {
            if (ms.Length > MaxHeaderBytes) return null;
            int n = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (n == 0) return null;
            ms.Write(buffer, 0, n);
            headerEnd = FindHeaderEnd(ms.GetBuffer(), (int)ms.Length);
        }

        byte[] all = ms.GetBuffer();
        int totalLen = (int)ms.Length;
        string headerText = Encoding.UTF8.GetString(all, 0, headerEnd);
        var lines = headerText.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return null;

        var requestParts = lines[0].Split(' ');
        if (requestParts.Length < 2) return null;

        string method = requestParts[0].ToUpperInvariant();
        string rawTarget = requestParts[1];
        string path = rawTarget;
        string query = string.Empty;
        int qIdx = rawTarget.IndexOf('?');
        if (qIdx >= 0)
        {
            path = rawTarget[..qIdx];
            query = rawTarget[(qIdx + 1)..];
        }

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Skip(1))
        {
            int colon = line.IndexOf(':');
            if (colon > 0)
                headers[line[..colon].Trim()] = line[(colon + 1)..].Trim();
        }

        int contentLength = 0;
        if (headers.TryGetValue("Content-Length", out var clText) && int.TryParse(clText, out int cl))
        {
            if (cl < 0 || cl > MaxBodyBytes) return null;
            contentLength = cl;
        }

        string body = string.Empty;
        if (contentLength > 0)
        {
            byte[] bodyBuf = new byte[contentLength];
            int bodyStart = headerEnd + 4;
            int have = Math.Min(totalLen - bodyStart, contentLength);
            if (have > 0) Buffer.BlockCopy(all, bodyStart, bodyBuf, 0, have);
            while (have < contentLength)
            {
                int n = await stream.ReadAsync(bodyBuf.AsMemory(have, contentLength - have), ct).ConfigureAwait(false);
                if (n == 0) break;
                have += n;
            }
            body = Encoding.UTF8.GetString(bodyBuf, 0, have);
        }

        return new HttpRequestInfo(method, path, query, body, headers);
    }

    private async Task RouteAsync(NetworkStream stream, HttpRequestInfo req, IPAddress? remoteIp, CancellationToken ct)
    {
        string method = req.Method;
        string path = req.Path;

        // Cross-site protection: browsers cannot add a custom header to a cross-origin POST without a
        // CORS preflight, and this server never answers preflights, so foreign web pages cannot post here.
        if (method == "POST" && !(req.Headers.TryGetValue("X-PubBingo", out var marker) && marker == "1"))
        {
            LogLine($"Rejected POST {path} from {remoteIp}: missing X-PubBingo header.");
            await WriteJsonAsync(stream, 403, "Forbidden", new { ok = false, message = "Forbidden." }, ct).ConfigureAwait(false);
            return;
        }

        if (method == "GET" && (path == "/" || path == "/index.html"))
        {
            await WriteBytesAsync(stream, 200, "OK", "text/html; charset=utf-8", MobileHtmlBytes, ct).ConfigureAwait(false);
            return;
        }

        if (method == "POST" && path == "/api/join")
        {
            if (IsJoinRateLimited(remoteIp))
            {
                LogLine($"Join rate limit hit for {remoteIp}.");
                await WriteJsonAsync(stream, 429, "Too Many Requests",
                    new { ok = false, message = "Too many join attempts. Please wait a minute and try again." }, ct).ConfigureAwait(false);
                return;
            }

            var join = JsonSerializer.Deserialize<JoinRequest>(req.Body, JsonOptions) ?? new JoinRequest();
            var player = GetOrCreatePlayer(join.PlayerId, join.Name);
            if (player == null)
            {
                await WriteJsonAsync(stream, 503, "Service Unavailable",
                    new { ok = false, message = $"This game is full ({MaxPlayers} players). Please ask the host for help." }, ct).ConfigureAwait(false);
                return;
            }
            await WriteJsonAsync(stream, 200, "OK", BuildStatePayload(player, false, ComputeStateKey(player, false)), ct).ConfigureAwait(false);
            return;
        }

        if (method == "GET" && path == "/api/state")
        {
            string? playerId = GetQueryParam(req.Query, "playerId");
            BingoPlayerSession? player = null;
            bool removed = false;
            if (!string.IsNullOrWhiteSpace(playerId))
            {
                if (_players.TryGetValue(playerId, out var existing))
                {
                    existing.LastSeenUtc = DateTime.UtcNow;
                    player = existing;
                }
                else if (_removedIds.ContainsKey(playerId))
                {
                    removed = true;
                }
            }

            // Cheap "nothing changed" answer: skips evaluation and serialisation of the full payload.
            string key = ComputeStateKey(player, removed);
            if (string.Equals(GetQueryParam(req.Query, "k"), key, StringComparison.Ordinal))
            {
                await WriteJsonAsync(stream, 200, "OK", new { unchanged = true }, ct).ConfigureAwait(false);
                return;
            }

            await WriteJsonAsync(stream, 200, "OK", BuildStatePayload(player, removed, key), ct).ConfigureAwait(false);
            return;
        }

        if (method == "POST" && path == "/api/claim")
        {
            var claim = JsonSerializer.Deserialize<ClaimRequest>(req.Body, JsonOptions) ?? new ClaimRequest();
            if (string.IsNullOrWhiteSpace(claim.PlayerId) || !_players.TryGetValue(claim.PlayerId, out var player))
            {
                await WriteJsonAsync(stream, 404, "Not Found", new { ok = false, message = "Player session not found. Please rejoin." }, ct).ConfigureAwait(false);
                return;
            }

            await WriteJsonAsync(stream, 200, "OK", ProcessClaim(player), ct).ConfigureAwait(false);
            return;
        }

        await WriteResponseAsync(stream, 404, "Not Found", "text/plain", "Not Found", ct).ConfigureAwait(false);
    }

    /// <summary>Validates and evaluates a BINGO claim. Public for testing.</summary>
    public object ProcessClaim(BingoPlayerSession player)
    {
        var now = DateTime.UtcNow;
        player.LastSeenUtc = now;

        if (_engine.IsGameOver)
            return new { ok = false, message = "This game is already over — a winner has been confirmed." };

        if (_engine.IsBingoClaimed)
            return new { ok = false, message = "A BINGO is already being verified — hang tight!" };

        if (now - player.LastClaimUtc < ClaimCooldown)
            return new { ok = false, message = "Please wait a few seconds before claiming again." };

        player.LastClaimUtc = now;

        // Claims are authoritative: always evaluate fresh (never trust the cache).
        int version = _engine.Version;
        int cardRev = player.CardRev;
        bool freeWild = _engine.FreeSpaceWild;
        var eval = BingoCardService.EvaluateCard(player.CardNumbers, _engine.CalledSnapshot, _engine.CurrentPattern, freeWild);
        if (eval.IsWinner && StrictWinWindow)
        {
            var snap = _engine.CalledSnapshot;
            if (snap.Count > 0)
            {
                var before = BingoCardService.EvaluateCard(player.CardNumbers, snap.Take(snap.Count - 1).ToArray(), _engine.CurrentPattern, freeWild);
                if (before.IsWinner)
                {
                    eval = new BingoCardCheckResult
                    {
                        IsWinner = false,
                        MatchedIndices = eval.MatchedIndices,
                        SquaresAway = 0,
                        Reason = "Too late — you had BINGO before the last ball was called."
                    };
                }
            }
        }

        ApplyEval(player, eval, version, cardRev, freeWild);
        LogLine($"Claim by {player.DisplayName}: {(eval.IsWinner ? "VERIFIED" : eval.Reason)}");
        player.StatusNote = eval.IsWinner ? "BINGO VERIFIED!" : "Claim checked";

        BingoClaimReceived?.Invoke(this, new BingoClaimEventArgs { Player = player, Result = eval });
        PlayersChanged?.Invoke(this, EventArgs.Empty);

        return new
        {
            ok = eval.IsWinner,
            message = eval.IsWinner
                ? $"BINGO VERIFIED! The host has been notified for {player.DisplayName}!"
                : eval.Reason.StartsWith("Too late", StringComparison.Ordinal) ? eval.Reason : $"Not quite yet — {eval.Reason}",
            winningLineIndices = eval.WinningLineIndices,
            matchedIndices = eval.MatchedIndices
        };
    }

    private static string? GetQueryParam(string query, string key)
    {
        if (string.IsNullOrEmpty(query)) return null;
        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int eq = part.IndexOf('=');
            if (eq < 0) continue;
            string k = Uri.UnescapeDataString(part[..eq]);
            if (string.Equals(k, key, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(part[(eq + 1)..]);
            }
        }
        return null;
    }

    private static bool IsValidPlayerId(string? id) =>
        !string.IsNullOrEmpty(id) && id.Length <= 32 && id.All(char.IsAsciiLetterOrDigit);

    private static readonly string[] BlockedExactWords =
        ["shit", "bitch", "asshole", "whore", "slut", "nigger", "faggot", "bastard", "twat", "wanker"];
    private static readonly string[] BlockedPrefixes = ["fuck", "cunt", "nigg"];

    internal static bool IsOffensiveName(string name)
    {
        var tokens = name.ToLowerInvariant().Split(
            [.. name.Where(c => !char.IsLetter(c)).Distinct()], StringSplitOptions.RemoveEmptyEntries);
        foreach (var raw in tokens)
        {
            string t = new(raw.Where(char.IsLetter).ToArray());
            if (BlockedExactWords.Contains(t) || BlockedPrefixes.Any(p => t.StartsWith(p, StringComparison.Ordinal)))
                return true;
        }
        string squashed = new(name.ToLowerInvariant().Where(char.IsLetter).ToArray());
        return BlockedPrefixes.Any(p => squashed.StartsWith(p, StringComparison.Ordinal));
    }

    private string CleanName(string? rawName)
    {
        string name = new((rawName ?? string.Empty).Where(c => !char.IsControl(c)).ToArray());
        name = name.Trim();
        if (NameFilterEnabled && IsOffensiveName(name)) name = "Player";
        if (name.Length == 0) name = "Player";
        if (name.Length > 28) name = name[..28].TrimEnd();
        return name;
    }

    // Caller must hold _cardLock.
    private string MakeUniqueName(string baseName, string? exceptPlayerId)
    {
        bool Taken(string n) => _players.Values.Any(p =>
            !string.Equals(p.PlayerId, exceptPlayerId, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.DisplayName, n, StringComparison.OrdinalIgnoreCase));

        if (!Taken(baseName)) return baseName;
        for (int i = 2; i < 1000; i++)
        {
            string suffix = $" {i}";
            string candidate = (baseName.Length + suffix.Length > 28 ? baseName[..(28 - suffix.Length)] : baseName) + suffix;
            if (!Taken(candidate)) return candidate;
        }
        return baseName;
    }

    /// <summary>Creates or refreshes a player session. Returns null when the lobby is full.</summary>
    public BingoPlayerSession? GetOrCreatePlayer(string? playerId, string? rawName)
    {
        string cleanName = CleanName(rawName);
        string? id = IsValidPlayerId(playerId) ? playerId : null;
        BingoPlayerSession result;

        lock (_cardLock)
        {
            // An explicit join (button press) always clears a previous host removal.
            if (id != null) _removedIds.TryRemove(id, out _);

            if (id != null && _players.TryGetValue(id, out var existing))
            {
                if (!string.IsNullOrWhiteSpace(rawName))
                {
                    existing.DisplayName = MakeUniqueName(cleanName, existing.PlayerId);
                }
                if (existing.CardNumbers == null || existing.CardNumbers.Length != 25)
                {
                    existing.CardNumbers = BingoCardService.GenerateUniqueCard(_cardSignatures);
                }
                existing.LastSeenUtc = DateTime.UtcNow;
                result = existing;
            }
            else
            {
                if (_players.Count >= MaxPlayers) return null;

                id ??= Guid.NewGuid().ToString("N")[..12];
                result = new BingoPlayerSession
                {
                    PlayerId = id,
                    DisplayName = MakeUniqueName(cleanName, null),
                    CardNumbers = BingoCardService.GenerateUniqueCard(_cardSignatures)
                };
                _players[id] = result;
            }
        }

        RequestSave();
        PlayersChanged?.Invoke(this, EventArgs.Empty);
        return result;
    }

    // Anything that can change what a phone shows. Phones echo it back as ?k= to skip unchanged payloads.
    private string ComputeStateKey(BingoPlayerSession? player, bool removed) =>
        $"{_engine.Version}.{player?.CardRev ?? -1}.{(removed ? 1 : 0)}.{(_engine.FreeSpaceWild ? 1 : 0)}|{player?.DisplayName}|{_getPrizeText()}|{_getVenueName()}";

    private object BuildStatePayload(BingoPlayerSession? player, bool removed, string stateKey)
    {
        var called = _engine.CalledSnapshot;
        int? current = called.Count > 0 ? called[^1] : null;
        BingoCardCheckResult? eval = player != null ? EvaluatePlayer(player) : null;

        return new
        {
            venueName = _getVenueName(),
            prizeText = _getPrizeText(),
            gameNumber = _engine.GameNumber,
            patternName = _engine.CurrentPattern.Name,
            patternShortRule = _engine.CurrentPattern.ShortRule,
            patternCells = _engine.CurrentPattern.Cells,
            freeSpaceWild = _engine.FreeSpaceWild,
            currentBall = current,
            currentBallCall = current.HasValue ? BingoBallHelper.FormatCall(current.Value) : null,
            currentBallLetter = current.HasValue ? BingoBallHelper.GetLetterString(current.Value) : null,
            currentBallAccent = current.HasValue ? BingoBallHelper.GetColumnAccentHex(current.Value) : "#F59E0B",
            calledNumbers = called,
            recentCalls = called.Reverse().Take(8).Select(n => new
            {
                number = n,
                call = BingoBallHelper.FormatCall(n),
                accent = BingoBallHelper.GetColumnAccentHex(n)
            }).ToArray(),
            calledCount = called.Count,
            isBingoClaimed = _engine.IsBingoClaimed,
            isGameOver = _engine.IsGameOver,
            winnerName = _engine.WinnerName,
            removed,
            stateKey,
            player = player == null ? null : new
            {
                playerId = player.PlayerId,
                name = player.DisplayName,
                card = player.CardNumbers,
                matchedIndices = eval?.MatchedIndices ?? [],
                winningLineIndices = eval?.WinningLineIndices ?? [],
                isWinner = eval?.IsWinner ?? false,
                squaresAway = eval?.SquaresAway ?? BingoCardService.UnknownAway,
                statusText = eval?.Reason ?? ""
            }
        };
    }

    private static async Task WriteJsonAsync(NetworkStream stream, int statusCode, string reason, object data, CancellationToken ct)
    {
        string json = JsonSerializer.Serialize(data, JsonOptions);
        await WriteResponseAsync(stream, statusCode, reason, "application/json; charset=utf-8", json, ct).ConfigureAwait(false);
    }

    private static Task WriteResponseAsync(NetworkStream stream, int statusCode, string reason, string contentType, string body, CancellationToken ct) =>
        WriteBytesAsync(stream, statusCode, reason, contentType, Encoding.UTF8.GetBytes(body), ct);

    private static async Task WriteBytesAsync(NetworkStream stream, int statusCode, string reason, string contentType, byte[] bodyBytes, CancellationToken ct)
    {
        string header =
            $"HTTP/1.1 {statusCode} {reason}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {bodyBytes.Length}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Connection: close\r\n\r\n";
        byte[] headerBytes = Encoding.ASCII.GetBytes(header);
        await stream.WriteAsync(headerBytes, ct).ConfigureAwait(false);
        await stream.WriteAsync(bodyBytes, ct).ConfigureAwait(false);
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    private static bool LooksVirtual(NetworkInterface ni)
    {
        string text = $"{ni.Name} {ni.Description}";
        string[] markers = ["virtual", "vmware", "hyper-v", "vethernet", "virtualbox", "wsl", "docker", "tap-", "vpn", "loopback", "bluetooth"];
        return markers.Any(m => text.Contains(m, StringComparison.OrdinalIgnoreCase));
    }

    internal static string DetectLocalLanIp()
    {
        try
        {
            var candidates = new List<(string Ip, bool HasGateway, bool Virtual)>();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                    ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                    continue;

                var props = ni.GetIPProperties();
                bool hasGateway = props.GatewayAddresses.Any(g =>
                    g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any));
                bool isVirtual = LooksVirtual(ni);

                foreach (var ua in props.UnicastAddresses)
                {
                    var a = ua.Address;
                    if (a.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(a))
                        continue;
                    var b = a.GetAddressBytes();
                    if (b[0] == 169 && b[1] == 254) // link-local (no DHCP)
                        continue;
                    candidates.Add((a.ToString(), hasGateway, isVirtual));
                }
            }

            var best = candidates
                .OrderByDescending(c => c.HasGateway && !c.Virtual)
                .ThenByDescending(c => c.HasGateway)
                .ThenBy(c => c.Virtual)
                .FirstOrDefault();

            if (best.Ip != null) return best.Ip;
        }
        catch { }

        return "127.0.0.1";
    }

    private bool IsJoinRateLimited(IPAddress? ip)
    {
        int limit = JoinRateLimitPerMinute;
        if (limit <= 0 || ip == null) return false;

        var now = DateTime.UtcNow;
        var window = TimeSpan.FromMinutes(1);
        var queue = _joinAttempts.GetOrAdd(ip.ToString(), _ => new Queue<DateTime>());
        bool limited;
        lock (queue)
        {
            while (queue.Count > 0 && now - queue.Peek() > window) queue.Dequeue();
            limited = queue.Count >= limit;
            if (!limited) queue.Enqueue(now);
        }

        if (_joinAttempts.Count > 2000) // keep the table bounded
        {
            foreach (var kv in _joinAttempts)
            {
                lock (kv.Value)
                {
                    while (kv.Value.Count > 0 && now - kv.Value.Peek() > window) kv.Value.Dequeue();
                    if (kv.Value.Count == 0) _joinAttempts.TryRemove(kv.Key, out _);
                }
            }
        }
        return limited;
    }

    private void LogLine(string message)
    {
        try { Log?.Invoke(message); } catch { }
    }

    /// <summary>Connects to this server's own join address to confirm it is listening where the QR code points.</summary>
    public async Task<(bool Ok, string Message)> SelfTestAsync()
    {
        if (!IsRunning) return (false, "Server is not running.");
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            using var client = new TcpClient();
            await client.ConnectAsync(LocalIpAddress, _port, cts.Token).ConfigureAwait(false);
            var stream = client.GetStream();
            await stream.WriteAsync(Encoding.ASCII.GetBytes("GET /api/state HTTP/1.1\r\nHost: selftest\r\nConnection: close\r\n\r\n"), cts.Token).ConfigureAwait(false);
            var buf = new byte[32];
            int n = await stream.ReadAsync(buf, cts.Token).ConfigureAwait(false);
            bool ok = Encoding.ASCII.GetString(buf, 0, n).StartsWith("HTTP/1.1 200", StringComparison.Ordinal);
            return ok
                ? (true, $"Server answers at {JoinUrl} from this PC. Phones on the same Wi-Fi also need the firewall to allow it.")
                : (false, "Server answered with an unexpected response.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not reach {JoinUrl} from this PC: {ex.Message}");
        }
    }

    // ---- Session persistence (restore players/cards after a restart) ----

    private sealed class StoredSession
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int[] Card { get; set; } = [];
    }

    private sealed class StoredLobby
    {
        public DateTime SavedUtc { get; set; }
        public List<StoredSession> Players { get; set; } = [];
    }

    private void RequestSave()
    {
        if (string.IsNullOrWhiteSpace(SessionStorePath)) return;
        if (Interlocked.Exchange(ref _saveQueued, 1) == 1) return;
        _ = Task.Run(async () =>
        {
            await Task.Delay(500).ConfigureAwait(false); // coalesce bursts of joins
            Interlocked.Exchange(ref _saveQueued, 0);
            SaveSessionsNow();
        });
    }

    public void SaveSessionsNow()
    {
        string? path = SessionStorePath;
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            StoredLobby lobby;
            lock (_cardLock)
            {
                lobby = new StoredLobby
                {
                    SavedUtc = DateTime.UtcNow,
                    Players = [.. _players.Values.Select(p => new StoredSession { Id = p.PlayerId, Name = p.DisplayName, Card = p.CardNumbers })]
                };
            }
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(lobby, JsonOptions));
            File.Move(tmp, path, overwrite: true);
        }
        catch (Exception ex)
        {
            LogLine($"Could not save sessions: {ex.Message}");
        }
    }

    /// <summary>Restores players saved in the last 12 hours. Only runs when the lobby is empty.</summary>
    public int LoadSessions()
    {
        string? path = SessionStorePath;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) || !_players.IsEmpty) return 0;
        try
        {
            var lobby = JsonSerializer.Deserialize<StoredLobby>(File.ReadAllText(path), JsonOptions);
            if (lobby == null || DateTime.UtcNow - lobby.SavedUtc > TimeSpan.FromHours(12)) return 0;

            int restored = 0;
            lock (_cardLock)
            {
                foreach (var s in lobby.Players)
                {
                    if (restored >= MaxPlayers || !IsValidPlayerId(s.Id) || s.Card.Length != 25 ||
                        s.Card.Any(n => n < 0 || n > BingoBallHelper.MaxBall))
                        continue;

                    _cardSignatures.Add(BingoCardService.GetCardSignature(s.Card));
                    _players[s.Id] = new BingoPlayerSession
                    {
                        PlayerId = s.Id,
                        DisplayName = CleanName(s.Name),
                        CardNumbers = s.Card,
                        LastSeenUtc = DateTime.UtcNow - BingoPlayerSession.OnlineWindow - TimeSpan.FromSeconds(1) // offline until the phone polls
                    };
                    restored++;
                }
            }
            if (restored > 0)
            {
                LogLine($"Restored {restored} player(s) from the previous session.");
                PlayersChanged?.Invoke(this, EventArgs.Empty);
            }
            return restored;
        }
        catch (Exception ex)
        {
            LogLine($"Could not load sessions: {ex.Message}");
            return 0;
        }
    }

    public void Dispose()
    {
        _engine.StateChanged -= OnEngineStateChanged;
        Stop();
        _connectionGate.Dispose();
    }

    private sealed class JoinRequest
    {
        public string? PlayerId { get; set; }
        public string? Name { get; set; }
    }

    private sealed class ClaimRequest
    {
        public string? PlayerId { get; set; }
    }

    private const string MobileHtmlPage = """
<!DOCTYPE html>
<html lang="en" data-theme="system">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>Pub Bingo — Player Card</title>
<style>
  :root {
    --bg: #0a0e17;
    --surface: #111827;
    --surface-2: #1e293b;
    --border: #334155;
    --text: #f8fafc;
    --muted: #94a3b8;
    --accent: #10b981;
    --accent-2: #f59e0b;
    --danger: #ef4444;
    --cell-bg: #1e293b;
    --cell-text: #f1f5f9;
    --daub-bg: #059669;
    --daub-ring: #34d399;
    --win-bg: #f59e0b;
    --win-text: #0a0e17;
  }
  @media (prefers-color-scheme: light) {
    :root[data-theme="system"] {
      --bg: #f1f5f9;
      --surface: #ffffff;
      --surface-2: #e2e8f0;
      --border: #cbd5e1;
      --text: #0f172a;
      --muted: #475569;
      --cell-bg: #f8fafc;
      --cell-text: #0f172a;
      --daub-bg: #10b981;
      --daub-ring: #047857;
    }
  }
  :root[data-theme="light"] {
    --bg: #f1f5f9;
    --surface: #ffffff;
    --surface-2: #e2e8f0;
    --border: #cbd5e1;
    --text: #0f172a;
    --muted: #475569;
    --cell-bg: #f8fafc;
    --cell-text: #0f172a;
    --daub-bg: #10b981;
    --daub-ring: #047857;
  }
  * { box-sizing: border-box; -webkit-tap-highlight-color: transparent; }
  body {
    margin: 0; font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif;
    background: var(--bg); color: var(--text); min-height: 100vh;
    display: flex; flex-direction: column; align-items: center; padding: 12px;
  }
  .app { width: 100%; max-width: 460px; display: flex; flex-direction: column; gap: 10px; }
  .card-panel {
    background: var(--surface); border: 1px solid var(--border);
    border-radius: 16px; padding: 14px; box-shadow: 0 6px 20px rgba(0,0,0,0.18);
  }
  .top-row { display: flex; justify-content: space-between; align-items: center; gap: 8px; }
  .brand { font-weight: 900; font-size: 1.05rem; color: var(--accent); letter-spacing: 0.04em; }
  .theme-select {
    background: var(--surface-2); color: var(--text); border: 1px solid var(--border);
    border-radius: 8px; padding: 4px 8px; font-size: 0.8rem; font-weight: 600;
  }
  .sub { font-size: 0.8rem; color: var(--muted); }
  .ball-banner {
    display: flex; align-items: center; justify-content: space-between; gap: 12px;
  }
  .big-ball {
    min-width: 68px; height: 68px; border-radius: 50%;
    display: flex; flex-direction: column; align-items: center; justify-content: center;
    background: var(--accent-2); color: #0a0e17; font-weight: 900;
    box-shadow: 0 0 0 3px rgba(255,255,255,0.2);
  }
  .big-ball .ltr { font-size: 0.72rem; line-height: 1; }
  .big-ball .num { font-size: 1.55rem; line-height: 1.05; }
  .recent { display: flex; gap: 6px; overflow-x: auto; padding-top: 8px; }
  .chip {
    flex: 0 0 auto; padding: 3px 8px; border-radius: 999px; font-size: 0.75rem;
    font-weight: 800; color: #fff;
  }
  .bingo-grid { display: grid; grid-template-columns: repeat(5, 1fr); gap: 6px; }
  .hdr {
    text-align: center; font-weight: 900; font-size: 1.1rem; padding: 6px 0;
    border-radius: 8px; color: #fff;
  }
  .h-B { background: #3b82f6; } .h-I { background: #ef4444; }
  .h-N { background: #f59e0b; } .h-G { background: #10b981; } .h-O { background: #a855f7; }
  .cell {
    aspect-ratio: 1 / 1; border-radius: 12px; border: 2px solid var(--border);
    background: var(--cell-bg); color: var(--cell-text);
    display: flex; align-items: center; justify-content: center;
    font-size: 1.25rem; font-weight: 900; cursor: pointer; user-select: none;
    transition: transform 0.08s ease, background 0.15s ease, border-color 0.15s ease;
  }
  .cell:active { transform: scale(0.94); }
  .cell.free { font-size: 0.78rem; letter-spacing: 0.04em; color: var(--accent-2); }
  .cell.daubed {
    background: var(--daub-bg); border-color: var(--daub-ring); color: #ffffff;
  }
  .cell.called-hint { border-color: var(--accent-2); }
  .cell.winner {
    background: var(--win-bg) !important; border-color: #fde047 !important;
    color: var(--win-text) !important; animation: pulse 0.9s infinite alternate;
  }
  @keyframes pulse { from { transform: scale(1); } to { transform: scale(1.04); } }
  .btn {
    width: 100%; border: none; border-radius: 12px; padding: 13px 16px;
    font-size: 1.05rem; font-weight: 900; cursor: pointer; letter-spacing: 0.03em;
  }
  .btn-bingo { background: linear-gradient(135deg, #f59e0b, #ea580c); color: #0a0e17; }
  .btn-join { background: var(--accent); color: #052e16; }
  .btn:disabled { opacity: 0.55; cursor: not-allowed; }
  .btn-bingo.ready { animation: readyPulse 0.8s infinite alternate; box-shadow: 0 0 18px 4px rgba(245,158,11,0.7); }
  @keyframes readyPulse { from { transform: scale(1); } to { transform: scale(1.03); } }
  .conn-banner { padding: 7px 12px; border-radius: 10px; font-size: 0.82rem; font-weight: 800; text-align: center; background: #92400e; color: #fde68a; }
  input[type="text"] {
    width: 100%; padding: 12px; border-radius: 10px; border: 1px solid var(--border);
    background: var(--surface-2); color: var(--text); font-size: 1rem; margin: 8px 0 12px;
  }
  .status-bar {
    padding: 9px 12px; border-radius: 10px; font-size: 0.86rem; font-weight: 700;
    background: var(--surface-2); text-align: center;
  }
  .status-win { background: #f59e0b; color: #0a0e17; }
  .status-err { background: #7f1d1d; color: #fecaca; }
  .toggle-row { display: flex; justify-content: space-between; align-items: center; font-size: 0.85rem; }
  .hidden { display: none !important; }
</style>
</head>
<body>
<div class="app">
  <div id="connBanner" class="conn-banner hidden" role="status">📶 Reconnecting to the game…</div>
  <div class="card-panel top-row">
    <div>
      <div class="brand">🎱 PUB BINGO</div>
      <div class="sub" id="venueName">Live Player Card</div>
    </div>
    <select id="themeSelect" class="theme-select" aria-label="Theme">
      <option value="system">System</option>
      <option value="dark">Dark</option>
      <option value="light">Light</option>
    </select>
  </div>

  <!-- Join Screen -->
  <div class="card-panel" id="joinScreen">
    <h2 style="margin:0 0 6px;">Join the Game</h2>
    <div class="sub">Enter your name to get your own unique 5×5 Bingo card.</div>
    <input type="text" id="playerNameInput" maxlength="28" placeholder="Your Name (e.g. Alex)" />
    <div id="joinError" class="status-bar status-err hidden" style="margin-bottom:10px;"></div>
    <button class="btn btn-join" id="joinBtn">Get My Bingo Card</button>
  </div>

  <!-- Game Screen -->
  <div id="gameScreen" class="hidden" style="display:flex; flex-direction:column; gap:10px;">
    <div class="card-panel">
      <div class="ball-banner">
        <div>
          <div class="sub" id="gameInfo">Game #1</div>
          <div style="font-weight:900; font-size:1.05rem;" id="patternName">Standard Bingo</div>
          <div class="sub" id="prizeInfo"></div>
        </div>
        <div class="big-ball" id="bigBall">
          <div class="ltr" id="ballLtr">WAIT</div>
          <div class="num" id="ballNum">—</div>
        </div>
      </div>
      <div class="recent" id="recentCalls"></div>
    </div>

    <div class="card-panel">
      <div class="top-row" style="margin-bottom:8px;">
        <div>
          <div style="font-weight:800; font-size:0.9rem;" id="playerLabel">Card</div>
          <div class="sub" id="awayInfo"></div>
        </div>
        <label class="toggle-row" style="gap:6px; cursor:pointer;">
          <input type="checkbox" id="autoDaub" checked />
          <span class="sub">Auto-daub</span>
        </label>
      </div>
      <div class="bingo-grid" id="bingoGrid"></div>
    </div>

    <div id="statusMsg" class="status-bar hidden"></div>
    <button class="btn btn-bingo" id="claimBtn">🚨 BINGO!</button>
  </div>
</div>

<script>
  const themeSelect = document.getElementById('themeSelect');
  const savedTheme = localStorage.getItem('pb_theme') || 'system';
  document.documentElement.setAttribute('data-theme', savedTheme);
  themeSelect.value = savedTheme;
  themeSelect.addEventListener('change', () => {
    document.documentElement.setAttribute('data-theme', themeSelect.value);
    localStorage.setItem('pb_theme', themeSelect.value);
  });

  let playerId = localStorage.getItem('pb_player_id') || '';
  let playerName = localStorage.getItem('pb_player_name') || '';
  let currentGameNumber = null;
  let manualDaubs = new Set(JSON.parse(localStorage.getItem('pb_daubs') || '[]'));
  let lastCardKey = localStorage.getItem('pb_card_key') || '';
  let lastState = null;
  let lastRenderSig = '';
  let lastStateKey = '';
  let pollDelay = 2000;
  let pollFailures = 0;
  let wasWinner = false;
  let transientMsg = null; // { text, kind, until }

  const joinScreen = document.getElementById('joinScreen');
  const gameScreen = document.getElementById('gameScreen');
  const nameInput = document.getElementById('playerNameInput');
  const joinBtn = document.getElementById('joinBtn');
  const claimBtn = document.getElementById('claimBtn');
  const autoDaub = document.getElementById('autoDaub');
  const statusMsg = document.getElementById('statusMsg');

  autoDaub.addEventListener('change', () => {
    if (lastState) renderState(lastState, true);
  });

  if (playerName) nameInput.value = playerName;

  function showStatus(text, kind) {
    statusMsg.textContent = text;
    statusMsg.className = 'status-bar' + (kind === 'win' ? ' status-win' : kind === 'err' ? ' status-err' : '');
    statusMsg.classList.remove('hidden');
  }

  function hideStatus() { statusMsg.classList.add('hidden'); }

  function setConnected(ok) {
    pollFailures = ok ? 0 : pollFailures + 1;
    document.getElementById('connBanner').classList.toggle('hidden', pollFailures < 2);
  }

  // Short buzz + beep the moment the card becomes a winner (best effort; browsers may block audio).
  function celebrateWin() {
    try { if (navigator.vibrate) navigator.vibrate([200, 100, 200, 100, 400]); } catch { }
    try {
      const Ctx = window.AudioContext || window.webkitAudioContext;
      if (!Ctx) return;
      const ctx = new Ctx();
      [660, 880, 1320].forEach((f, i) => {
        const o = ctx.createOscillator(), g = ctx.createGain();
        o.frequency.value = f; o.connect(g); g.connect(ctx.destination);
        g.gain.value = 0.15;
        o.start(ctx.currentTime + i * 0.13); o.stop(ctx.currentTime + i * 0.13 + 0.11);
      });
      setTimeout(() => ctx.close(), 800);
    } catch { }
  }

  // Short-lived message (claim result). Auto-clears so it never goes stale across games.
  function flashStatus(text, kind) {
    transientMsg = { text, kind, until: Date.now() + 6000 };
    showStatus(text, kind);
    setTimeout(() => { if (lastState) renderState(lastState, true); }, 6100);
  }

  function resetToJoin(message) {
    playerId = '';
    localStorage.removeItem('pb_player_id');
    lastState = null;
    lastRenderSig = '';
    lastStateKey = '';
    gameScreen.classList.add('hidden');
    joinScreen.classList.remove('hidden');
    const je = document.getElementById('joinError');
    if (message && je) { je.textContent = message; je.classList.remove('hidden'); }
  }

  async function errorMessageFrom(res) {
    let m = `Server returned ${res.status}`;
    try { const j = await res.json(); if (j && j.message) m = j.message; } catch { }
    return m;
  }

  async function joinGame(name) {
    const joinError = document.getElementById('joinError');
    if (joinError) joinError.classList.add('hidden');
    joinBtn.disabled = true;
    try {
      const res = await fetch('/api/join', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-PubBingo': '1' },
        body: JSON.stringify({ playerId, name })
      });
      if (!res.ok) {
        throw new Error(await errorMessageFrom(res));
      }
      const data = await res.json();
      if (data.player) {
        playerId = data.player.playerId;
        playerName = data.player.name;
        localStorage.setItem('pb_player_id', playerId);
        localStorage.setItem('pb_player_name', playerName);
        joinScreen.classList.add('hidden');
        gameScreen.classList.remove('hidden');
        renderState(data);
      } else {
        throw new Error('Card was not returned by server.');
      }
    } catch (err) {
      if (joinError) {
        joinError.textContent = `Could not generate card: ${err.message || err}`;
        joinError.classList.remove('hidden');
      }
    } finally {
      joinBtn.disabled = false;
    }
  }

  joinBtn.addEventListener('click', () => {
    const n = nameInput.value.trim() || 'Player';
    startFallbackAwake();
    joinGame(n);
  });

  claimBtn.addEventListener('click', async () => {
    if (!playerId) return;
    claimBtn.disabled = true;
    try {
      const res = await fetch('/api/claim', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'X-PubBingo': '1' },
        body: JSON.stringify({ playerId })
      });
      const data = await res.json();
      flashStatus(data.message || 'Claim sent.', data.ok ? 'win' : 'err');
    } catch {
      flashStatus('Connection error. Please try again.', 'err');
    } finally {
      claimBtn.disabled = false;
    }
  });

  function renderState(s, force) {
    lastState = s;
    if (s.stateKey) lastStateKey = s.stateKey;
    // Skip DOM rebuild when nothing changed (avoids flicker and lost taps between polls).
    const sig = JSON.stringify(s) + '|' + autoDaub.checked + '|' + (transientMsg && transientMsg.until > Date.now() ? transientMsg.text : '');
    if (!force && sig === lastRenderSig) return;
    lastRenderSig = sig;
    document.getElementById('venueName').textContent = s.venueName || 'Live Player Card';
    document.getElementById('gameInfo').textContent = `Game #${s.gameNumber} • ${s.calledCount}/75 called`;
    document.getElementById('patternName').textContent = s.patternName;
    document.getElementById('prizeInfo').textContent = s.prizeText ? `Prize: ${s.prizeText}` : '';
    updateWakeLock(!s.isGameOver);

    const bigBall = document.getElementById('bigBall');
    document.getElementById('ballLtr').textContent = s.currentBallLetter || 'WAIT';
    document.getElementById('ballNum').textContent = s.currentBall || '—';
    bigBall.style.background = s.currentBallAccent || '#f59e0b';

    const recent = document.getElementById('recentCalls');
    recent.innerHTML = '';
    (s.recentCalls || []).forEach(c => {
      const el = document.createElement('div');
      el.className = 'chip';
      el.style.background = c.accent;
      el.textContent = c.call;
      recent.appendChild(el);
    });

    // Status banner always reflects current state; stale messages are cleared.
    if (transientMsg && transientMsg.until > Date.now()) {
      showStatus(transientMsg.text, transientMsg.kind);
    } else if (s.isGameOver) {
      showStatus(`🏆 Game Over — Winner: ${s.winnerName}`, 'win');
    } else if (s.isBingoClaimed) {
      showStatus('🚨 BINGO CLAIMED — Host is verifying!', 'win');
    } else if (s.player && s.player.isWinner) {
      showStatus('🎉 You have a BINGO! Tap the BINGO! button!', 'win');
    } else {
      hideStatus();
    }

    if (!s.player) return;
    const nowWinner = !!s.player.isWinner && !s.isGameOver;
    if (nowWinner && !wasWinner) celebrateWin();
    wasWinner = nowWinner;
    claimBtn.classList.toggle('ready', nowWinner);
    const away = Number(s.player.squaresAway);
    document.getElementById('awayInfo').textContent =
      s.player.isWinner ? '🎉 BINGO!' :
      (away > 0 && away < 99 ? (away === 1 ? '🔥 Just 1 square to go!' : `${away} squares to go`) : '');
    document.getElementById('playerLabel').textContent = `${s.player.name}'s Card`;

    const cardKey = `${s.gameNumber}:${(s.player.card || []).join(',')}`;
    if (cardKey !== lastCardKey) {
      lastCardKey = cardKey;
      currentGameNumber = s.gameNumber;
      manualDaubs.clear();
      wasWinner = false;
      localStorage.setItem('pb_card_key', cardKey);
      localStorage.setItem('pb_daubs', '[]');
    }

    const calledSet = new Set((s.calledNumbers || []).map(n => Number(n)));
    const winSet = new Set((s.player.winningLineIndices || []).map(i => Number(i)));
    const grid = document.getElementById('bingoGrid');
    grid.innerHTML = '';

    ['B','I','N','G','O'].forEach(l => {
      const h = document.createElement('div');
      h.className = `hdr h-${l}`;
      h.textContent = l;
      grid.appendChild(h);
    });

    (s.player.card || []).forEach((rawNum, idx) => {
      const num = Number(rawNum);
      const cell = document.createElement('div');
      const isFree = idx === 12;
      const isCalled = isFree ? !!s.freeSpaceWild : calledSet.has(num);
      const isDaubed = (autoDaub.checked && isCalled) || manualDaubs.has(idx);

      cell.className = 'cell' +
        (isFree ? ' free' : '') +
        (isDaubed ? ' daubed' : '') +
        (!isDaubed && isCalled ? ' called-hint' : '') +
        (winSet.has(idx) ? ' winner' : '');
      cell.textContent = isFree ? 'FREE' : num;
      cell.setAttribute('role', 'button');
      cell.setAttribute('tabindex', '0');
      cell.setAttribute('aria-pressed', isDaubed ? 'true' : 'false');
      cell.setAttribute('aria-label', isFree ? 'Free space' : `Number ${num}`);
      const toggle = () => {
        if (manualDaubs.has(idx)) manualDaubs.delete(idx);
        else manualDaubs.add(idx);
        localStorage.setItem('pb_daubs', JSON.stringify([...manualDaubs]));
        cell.classList.toggle('daubed');
        cell.setAttribute('aria-pressed', cell.classList.contains('daubed') ? 'true' : 'false');
      };
      cell.addEventListener('click', toggle);
      cell.addEventListener('keydown', e => {
        if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); toggle(); }
      });
      grid.appendChild(cell);
    });
  }

  async function poll() {
    if (!playerId || document.hidden) return; // no polling while the tab/screen is hidden
    try {
      // k = last state key we rendered; the server answers {unchanged:true} when nothing changed.
      const res = await fetch(`/api/state?playerId=${encodeURIComponent(playerId)}&k=${encodeURIComponent(lastStateKey)}`, { cache: 'no-store' });
      if (!res.ok) { pollDelay = Math.min(pollDelay * 2, 10000); setConnected(false); return; }
      pollDelay = 2000;
      setConnected(true);
      const data = await res.json();
      if (data.unchanged) return;
      if (data.removed) {
        // Host removed this player: do NOT auto-rejoin.
        resetToJoin('The host removed you from the game. Enter your name to rejoin.');
      } else if (data.player) {
        renderState(data);
      } else {
        // Server restarted and no longer has this player in memory; rejoin automatically.
        await joinGame(playerName || 'Player');
      }
    } catch { pollDelay = Math.min(pollDelay * 2, 10000); setConnected(false); }
  }

  let wakeLock = null;
  let wakeLockPending = false;
  let gameActive = false;
  let awakeVideo = null;
  let awakeTimer = null;

  // navigator.wakeLock only exists on secure (HTTPS) pages; the LAN URL is plain HTTP,
  // so fall back to a tiny muted looping canvas video (NoSleep-style). Needs a user gesture.
  function startFallbackAwake() {
    if (awakeVideo || ('wakeLock' in navigator)) return;
    try {
      const c = document.createElement('canvas');
      c.width = c.height = 4;
      const ctx = c.getContext('2d');
      let t = 0;
      const tick = () => { ctx.fillStyle = (t++ % 2) ? '#000' : '#010101'; ctx.fillRect(0, 0, 4, 4); };
      tick();
      awakeTimer = setInterval(tick, 1000);
      const v = document.createElement('video');
      v.setAttribute('playsinline', '');
      v.muted = true;
      v.srcObject = c.captureStream(1);
      v.style.cssText = 'position:fixed;width:1px;height:1px;opacity:0.01;pointer-events:none;';
      document.body.appendChild(v);
      v.play().then(() => { awakeVideo = v; }).catch(() => { v.remove(); clearInterval(awakeTimer); });
    } catch { }
  }

  function stopFallbackAwake() {
    if (awakeTimer) { clearInterval(awakeTimer); awakeTimer = null; }
    if (awakeVideo) { try { awakeVideo.pause(); awakeVideo.remove(); } catch { } awakeVideo = null; }
  }

  async function updateWakeLock(shouldKeepAwake) {
    gameActive = shouldKeepAwake;
    if (!shouldKeepAwake) stopFallbackAwake();
    if (!('wakeLock' in navigator)) return;
    try {
      if (shouldKeepAwake && !wakeLock && !wakeLockPending) {
        wakeLockPending = true;
        try {
          wakeLock = await navigator.wakeLock.request('screen');
          wakeLock.addEventListener('release', () => { wakeLock = null; });
        } finally { wakeLockPending = false; }
      } else if (!shouldKeepAwake && wakeLock) {
        await wakeLock.release();
        wakeLock = null;
      }
    } catch { }
  }

  document.addEventListener('pointerdown', () => { if (gameActive) startFallbackAwake(); }, { once: false });

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') {
      poll(); // catch up immediately when the phone is unlocked / tab shown
      if (gameActive && !wakeLock) updateWakeLock(true);
    }
  });

  if (playerId) {
    joinGame(playerName || 'Player');
  }
  async function pollLoop() {
    await poll();
    setTimeout(pollLoop, pollDelay); // backs off to 10s while the server is unreachable
  }
  setTimeout(pollLoop, 2000);
</script>
</body>
</html>
""";
}
