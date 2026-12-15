// Edited on Dec 15, 2026 @ 07:49:30 -> Add DefaultLocalSource constant, remove redundant _floatCurrentSingerToTop initializer, and make SavePerformanceHistory static
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyracist.Core.Helpers;
using Lyracist.Core.Interfaces;
using Lyracist.Core.Models;
using Lyracist.Models;
using Lyracist.Services.Display;
using Lyracist.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Lyracist.ViewModels;

public partial class PendingSong : ObservableObject
{
    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _artist = string.Empty;

    [ObservableProperty]
    private string _key = "0";

    [ObservableProperty]
    private double _tempo = 1.0;

    [ObservableProperty]
    private string _notes = string.Empty;

    [ObservableProperty]
    private string _source = RotationViewModel.DefaultLocalSource;

    [ObservableProperty]
    private string _externalLink = string.Empty;

    [ObservableProperty]
    private bool _isMusic;
}

public partial class RotationViewModel : BaseViewModel
{
    private readonly IDisplayService _display;
    private readonly IMediaEngine _mediaEngine;
    private readonly System.Windows.Threading.DispatcherTimer _roundEstimateTimer;
    private RoundEstimationInfo _roundEstimation = new();

    /// <summary>Summary notice of remaining round duration, performer counts, and estimated completion time (ETA).</summary>
    public string RoundEstimateNoticeText => _roundEstimation.SummaryText;

    /// <summary>Short summary notice of remaining round duration and ETA.</summary>
    public string RoundEstimateShortNoticeText => _roundEstimation.ShortSummaryText;

    /// <summary>Performers remaining in the current active round.</summary>
    public int RoundRemainingPerformersCount => _roundEstimation.PerformersRemaining;

    /// <summary>Estimated minutes remaining in the current round.</summary>
    public int RoundRemainingMinutes => _roundEstimation.RemainingMinutes;

    public void RecalculateRoundEstimation()
    {
        _roundEstimation = Lyracist.Shared.RotationHelpers.CalculateRoundEstimation(
            Rotation,
            isLastRound: IsLastRound,
            defaultEstimatedPerformanceSeconds: AppSettings.DefaultSongLengthMinutes * 60.0);

        OnPropertyChanged(nameof(RoundEstimateNoticeText));
        OnPropertyChanged(nameof(RoundEstimateShortNoticeText));
        OnPropertyChanged(nameof(RoundRemainingPerformersCount));
        OnPropertyChanged(nameof(RoundRemainingMinutes));
    }

    private void RecalculateAllWaitsAndEstimations()
    {
        Lyracist.Shared.RotationHelpers.RecalculateEstimatedWaits(Rotation, isLastRound: IsLastRound, defaultEstimatedPerformanceSeconds: AppSettings.DefaultSongLengthMinutes * 60.0, enabled: AppSettings.ShowEstimatedWaitTime);
        RecalculateRoundEstimation();
    }

    // Guards against the Rotation.CollectionChanged handler reacting mid-operation to the
    // intermediate RemoveAt+Insert pairs that RotationHelpers performs internally (e.g. inside
    // AdvanceRotationAfterFinished's float branch), which would otherwise fight the helper's own
    // reordering before it finishes and leave the current singer stuck instead of at the top.
    private bool _suppressRotationOrderSync;

    /// <summary>
    /// Runs <paramref name="action"/> with the CollectionChanged auto-sync handler suppressed, then
    /// re-syncs the rotation-start flag and (if enabled) floats the current singer to the top once,
    /// after the action's own list mutations have all completed.
    /// </summary>
    private void RunRotationOrderChange(Action action)
    {
        _suppressRotationOrderSync = true;
        try
        {
            action();
        }
        finally
        {
            _suppressRotationOrderSync = false;
        }

        Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
        if (FloatCurrentSingerToTop)
        {
            Lyracist.Shared.RotationHelpers.FloatCurrentSingerToTop(Rotation);
        }

        // Keeps wait-time badges current after every rotation-order change (move, set current,
        // skip, etc.), not just when a singer is marked done - otherwise a fresh rotation shows no
        // badges at all until the first singer finishes, since nothing else recalculates them.
        RecalculateAllWaitsAndEstimations();
    }

    /// <summary>Immediately recalculates (or clears) wait-time badges and refreshes the display -
    /// called when the DJ flips the "Show Estimated Wait Time" setting, so the change is reflected
    /// right away instead of waiting for the next rotation-order change.</summary>
    public void RefreshEstimatedWaitTimeVisibility()
    {
        RecalculateAllWaitsAndEstimations();
        _display.SetShowEstimatedWaitTime(AppSettings.ShowEstimatedWaitTime);
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    public event Action? RotationStateChanged;

    public event Action? RotationCleared;

    public event Action? SavedRotationReportCreated;

    public ObservableCollection<Singer> Rotation { get; } = [];

    public ObservableCollection<Singer> InactiveSingers { get; } = [];

    public ObservableCollection<string> SingerNames { get; } = [];

    public ObservableCollection<PerformedSong> SessionPerformedSongs { get; } = [];

    public const string DefaultLocalSource = "Local";

    [ObservableProperty]
    private bool _floatCurrentSingerToTop;

    [ObservableProperty]
    private bool _isLastRound;

    partial void OnIsLastRoundChanged(bool value)
    {
        if (value)
        {
            foreach (var singer in Rotation)
            {
                singer.HasSungInLastRound = false;
            }
        }
        Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: value);
        _display.SetLastRound(value);
        _display.UpdateRotation([.. Rotation]);
        RecalculateRoundEstimation();
        RotationStateChanged?.Invoke();
    }

    [RelayCommand]
    public void ToggleLastRound()
    {
        IsLastRound = !IsLastRound;
    }

    partial void OnFloatCurrentSingerToTopChanged(bool value)
    {
        AppSettings.FloatCurrentSingerToTop = value;
        if (value)
        {
            RunRotationOrderChange(() =>
            {
                var current = Lyracist.Shared.RotationHelpers.GetCurrentSinger(Rotation);
                if (current == null)
                {
                    var first = Rotation.FirstOrDefault(s => s.IsRotationStart && !s.IsInactive && !s.IsPaused && !s.IsSkipped)
                                ?? Rotation.FirstOrDefault(s => !s.IsInactive && !s.IsPaused && !s.IsSkipped);
                    if (first != null)
                    {
                        Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, first, floatCurrentToTop: true, isLastRound: IsLastRound);
                    }
                }
                else
                {
                    Lyracist.Shared.RotationHelpers.FloatCurrentSingerToTop(Rotation);
                }
            });
            RotationStateChanged?.Invoke();
            _display.UpdateRotation([.. Rotation]);
        }
    }

    public string SessionPerformedSongsText => SessionPerformedSongs.Count == 0
        ? "No songs performed in this session yet."
        : string.Join(Environment.NewLine, SessionPerformedSongs.Select(s => s.FormattedText));

    public void RecordPerformedSong(string singerName, string songTitle, string artist, string key = "0", string duetPartner = "", double tempo = 1.0)
    {
        if (string.IsNullOrWhiteSpace(singerName)) return;

        var performed = new PerformedSong
        {
            OrderNumber = SessionPerformedSongs.Count + 1,
            SingerName = singerName,
            DuetPartnerName = duetPartner ?? string.Empty,
            SongTitle = string.IsNullOrWhiteSpace(songTitle) ? "Unknown Song" : songTitle,
            Artist = artist ?? string.Empty,
            Key = key ?? "0",
            Tempo = tempo <= 0 ? 1.0 : tempo,
            PerformedAt = DateTime.Now
        };

        SessionPerformedSongs.Add(performed);
        OnPropertyChanged(nameof(SessionPerformedSongsText));
    }

    /// <summary>
    /// Checks whether a song has already been performed or is currently queued in the active rotation during this session.
    /// </summary>
    public bool IsSongInCurrentSession(string songTitle, string artist = "")
    {
        if (string.IsNullOrWhiteSpace(songTitle)) return false;
        string cleanTitle = songTitle.Trim();
        string cleanArtist = artist?.Trim() ?? string.Empty;

        // SessionPerformedSongs and Rotation are both ObservableCollections mutated only on the UI
        // thread elsewhere in this app, but this method is also invoked directly from
        // TabletLyricsServer's background request-handling thread (it runs its listen loop via
        // Task.Run), which can race with a UI-thread Add/Remove/Move mid-enumeration. Fails open
        // (treats it as not a duplicate) rather than blocking - see ReadWithConcurrentRetry's own
        // comment for why Dispatcher.Invoke isn't used here.
        return RotationHelpers.ReadWithConcurrentRetry(() =>
            SessionPerformedSongs.Any(s => RotationHelpers.IsSameSongLenient(s.SongTitle, s.Artist, cleanTitle, cleanArtist))
            || Rotation.Any(s => RotationHelpers.IsSameSongLenient(s.SongTitle, s.Artist, cleanTitle, cleanArtist)),
            fallback: false);
    }

    [RelayCommand]
    private void ClearPerformedSongs()
    {
        SessionPerformedSongs.Clear();
        OnPropertyChanged(nameof(SessionPerformedSongsText));
    }

    [RelayCommand]
    private void CopyPerformedSongs()
    {
        if (SessionPerformedSongs.Count == 0) return;
        try
        {
            System.Windows.Clipboard.SetText(SessionPerformedSongsText);
        }
        catch (Exception ex)
        {
            AppLogger.LogError(ex, "CopyPerformedSongs: failed to copy to clipboard");
        }
    }

    private readonly Dictionary<string, ObservableCollection<PendingSong>> _pendingSingerSongs = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<PendingSong> SelectedSingerQueue { get; } = [];

    [ObservableProperty]
    private Singer? _selectedSinger;

    partial void OnSelectedSingerChanged(Singer? oldValue, Singer? newValue)
    {
        RefreshSelectedSingerQueue();
    }

    public void RefreshSelectedSingerQueue()
    {
        SelectedSingerQueue.Clear();
        if (SelectedSinger != null && _pendingSingerSongs.TryGetValue(SelectedSinger.Name, out var queue))
        {
            foreach (var song in queue)
            {
                SelectedSingerQueue.Add(song);
            }
        }
    }

    [ObservableProperty]
    private string _newSingerName = string.Empty;

    [ObservableProperty]
    private string _newSingerSongTitle = string.Empty;

    [ObservableProperty]
    private string _newSingerArtist = string.Empty;

    [ObservableProperty]
    private string _newSingerNotes = string.Empty;

    [ObservableProperty]
    private string _newSingerKey = "0";

    [ObservableProperty]
    private string _newDuetPartnerName = string.Empty;

    [ObservableProperty]
    private bool _isNewSingerSpecial;

    public RotationViewModel(IDisplayService display, IMediaEngine mediaEngine)
    {
        _display = display;
        _mediaEngine = mediaEngine;
        _floatCurrentSingerToTop = AppSettings.FloatCurrentSingerToTop;
        Rotation.CollectionChanged += (_, e) =>
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
            {
                InvalidateUndo();
            }

            if (_suppressRotationOrderSync) return;

            Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
            if (FloatCurrentSingerToTop)
            {
                Lyracist.Shared.RotationHelpers.FloatCurrentSingerToTop(Rotation);
            }
            RecalculateRoundEstimation();
        };

        try
        {
            Wpf.Ui.Appearance.ApplicationThemeManager.Changed += (theme, accent) =>
            {
                // PerformedSong isn't INotifyPropertyChanged, so re-raising PropertyChanged for the
                // (unchanged) collection reference won't make the ListBox re-run item converters.
                // Resetting via Clear+re-Add forces WPF to regenerate containers against the new theme.
                var songs = SessionPerformedSongs.ToList();
                SessionPerformedSongs.Clear();
                foreach (var song in songs)
                {
                    SessionPerformedSongs.Add(song);
                }
            };
        }
        catch
        {
            // Ignore if theme manager is unattached
        }

        if (AppSettings.IsTestMode)
        {
            SeedSingers(AppSettings.TestSingerCount);
        }
        LoadSingerNames();

        _roundEstimateTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(15)
        };
        _roundEstimateTimer.Tick += (s, e) =>
        {
            RecalculateRoundEstimation();
        };
        _roundEstimateTimer.Start();
        RecalculateRoundEstimation();
    }

    public void SeedSingers(int count = 15)
    {
        Rotation.Clear();
        var sampleSingers = Lyracist.Shared.RotationHelpers.GenerateRandomTestSingers(count);
        foreach (var (name, song, artist) in sampleSingers)
        {
            Rotation.Add(new Singer
            {
                Name = name,
                SongTitle = song,
                Artist = artist,
                Score = 120,
                AverageRating = 4.5,
                RatingCount = 3
            });
        }

        // Save seed singers to DB for leaderboard
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                using var context = new Lyracist.Data.LyracistDbContext();
                foreach (var r in Rotation)
                {
                    var dbSinger = context.Singers.FirstOrDefault(s => s.Name == r.Name);
                    if (dbSinger == null)
                    {
                        dbSinger = new Lyracist.Data.Models.Singer
                        {
                            Name = r.Name,
                            JoinDate = System.DateTime.UtcNow,
                            Score = r.Score,
                            AverageRating = r.AverageRating,
                            RatingCount = r.RatingCount,
                            RatingPoints = (int)(r.AverageRating * r.RatingCount)
                        };
                        context.Singers.Add(dbSinger);
                    }
                    else
                    {
                        dbSinger.Score = r.Score;
                        dbSinger.AverageRating = r.AverageRating;
                        dbSinger.RatingCount = r.RatingCount;
                        dbSinger.RatingPoints = (int)(r.AverageRating * r.RatingCount);
                        context.Singers.Update(dbSinger);
                    }
                }
                context.SaveChanges();
            }
            catch (Exception ex)
            {
                AppLogger.LogError(ex, "SeedSingers: failed to save seed singers to database");
            }
        });

        // Deferred: seeding runs from the RotationViewModel constructor when test
        // mode is on, and UpdateRotation transitively resolves ShowFlowService,
        // which depends on RotationViewModel itself. Calling it synchronously here
        // would reenter this constructor before the DI container has cached the
        // singleton, causing unbounded recursive construction.
        System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
        {
            _display.UpdateRotation([.. Rotation]);
        });
    }

    public void ClearRotationQueue()
    {
        Rotation.Clear();
        WelcomeScreenService.Instance.ResetTonight();
        Core.Helpers.AppSettings.ClearScaryokeSpinHistory();
        RotationCleared?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    public void LoadSingerNames()
    {
        try
        {
            Lyracist.Data.LyracistDbContext.EnsureAndSyncDedicatedSingersDatabase();
            using var context = new Lyracist.Data.LyracistDbContext();
            var list = context.Singers
                .Select(s => new { s.Name, s.IsDistinctName })
                .AsEnumerable()
                .Where(s => NameFormatting.IsQualifyingDatabaseSingerName(s.Name, s.IsDistinctName))
                .Select(s => NameFormatting.CleanSingerName(s.Name))
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
            SingerNames.Clear();
            foreach (var name in list)
            {
                SingerNames.Add(name);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError(ex, "LoadSingerNames: failed to load singer names from database");
        }
    }

    partial void OnNewSingerNameChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            NewSingerNotes = string.Empty;
            return;
        }

        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                using var context = new Lyracist.Data.LyracistDbContext();
                var history = context.RotationEntries
                    .Include(r => r.Singer)
                    .Include(r => r.Song)
                    .Where(r => r.Singer!.Name == value && r.Status == "Finished")
                    .OrderByDescending(r => r.TimestampAdded)
                    .Select(r => r.Song!.Title + " - " + r.Song.Artist)
                    .Distinct()
                    .Take(5)
                    .ToList();

                if (history.Count > 0)
                {
                    string historyText = "Previously: " + string.Join(", ", history);
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        NewSingerNotes = historyText;
                    });
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(ex, "OnNewSingerNameChanged: failed to load singer history for notes autofill");
            }
        });
    }

    /// <summary>
    /// True when the singer (active or inactive) already has this exact song as their current song or in their pending queue.
    /// Lets callers report "already queued" instead of claiming a duplicate was added.
    /// </summary>
    public bool SingerAlreadyHasSong(string? singerName, string? title, string? artist)
    {
        if (string.IsNullOrWhiteSpace(singerName) || string.IsNullOrWhiteSpace(title)) return false;

        var singer = Rotation.FirstOrDefault(s => !s.IsMusic && RotationHelpers.IsSameSingerName(s.Name, singerName))
            ?? InactiveSingers.FirstOrDefault(s => !s.IsMusic && RotationHelpers.IsSameSingerName(s.Name, singerName));
        if (singer == null) return false;

        return RotationHelpers.IsSameSong(singer.SongTitle, singer.Artist, title, artist)
            || (_pendingSingerSongs.TryGetValue(singer.Name, out var list)
                && list.Any(p => RotationHelpers.IsSameSong(p.Title, p.Artist, title, artist)));
    }

    public sealed record AddSingerRequest(
        string Name,
        string Title,
        string Artist,
        string Key,
        string Notes,
        string Source = DefaultLocalSource,
        string ExternalLink = "",
        string DuetPartner = "",
        bool IsMusic = false,
        double Tempo = 1.0,
        bool IsSpecial = false);

#pragma warning disable S107 // Kept for backward compatibility with existing callers; delegates directly to AddSinger(AddSingerRequest)
    public void AddSinger(string name, string title, string artist, string key, string notes, string source = DefaultLocalSource, string externalLink = "", string duetPartner = "", bool isMusic = false, double tempo = 1.0, bool isSpecial = false)
#pragma warning restore S107
        => AddSinger(new AddSingerRequest(name, title, artist, key, notes, source, externalLink, duetPartner, isMusic, tempo, isSpecial));

    public void AddSinger(AddSingerRequest req)
    {
        if (!TryNormalizeSingerInput(req.Name, out string name))
        {
            return;
        }

        string duetPartner = NameFormatting.ProperCase(req.DuetPartner);
        string title = NameFormatting.ProperCase(req.Title);
        string artist = NameFormatting.ProperCase(req.Artist);
        var (key, tempo) = RecallSingerKeyAndTempo(name, title, artist, req.Key, req.Tempo, req.IsMusic);

        var normalized = req with
        {
            Name = name,
            Title = title,
            Artist = artist,
            Key = key,
            Tempo = tempo,
            DuetPartner = duetPartner
        };

        if (TryAddAnonymousMusicRequest(normalized))
        {
            return;
        }

        string activeVenue = AppSettings.SelectedVenue;
        System.Threading.Tasks.Task.Run(() =>
            Lyracist.Services.Database.SingerHistoryService.SaveHistory(
                normalized.Name, normalized.Title, normalized.Artist, normalized.Source,
                normalized.ExternalLink, normalized.Key, normalized.Tempo, activeVenue, incrementTimesPerformed: false));

        var stats = LoadExistingSingerStats(normalized.Name);

        if (TryUpdateExistingActiveSinger(normalized, stats) || TryReinstateInactiveSinger(normalized, stats))
        {
            return;
        }

        AddBrandNewRotationSinger(normalized, stats);
    }

    private static bool TryNormalizeSingerInput(string? rawName, out string normalizedName)
    {
        string cleanedName = NameFormatting.CleanSingerName(rawName ?? string.Empty);
        if (!string.IsNullOrWhiteSpace(cleanedName))
        {
            normalizedName = NameFormatting.ProperCase(cleanedName);
            return true;
        }

        if (string.Equals(rawName?.Trim(), "New Singer", StringComparison.OrdinalIgnoreCase))
        {
            normalizedName = string.Empty;
            return false;
        }

        normalizedName = NameFormatting.ProperCase(rawName ?? string.Empty);
        return true;
    }

    private static (string Key, double Tempo) RecallSingerKeyAndTempo(string name, string title, string artist, string key, double tempo, bool isMusic)
    {
        bool canAutoRecall = !isMusic && (string.IsNullOrWhiteSpace(key) || key == "0") && Math.Abs(tempo - 1.0) < 0.001 && !string.IsNullOrWhiteSpace(title);
        if (!canAutoRecall)
        {
            return (key, tempo);
        }

        var recalled = Lyracist.Services.Database.SingerHistoryService.GetSongHistory(name, title, artist);
        if (recalled.HasValue)
        {
            return (recalled.Value.Key, recalled.Value.Tempo);
        }

        return LoadDefaultSingerAudioKeyAndTempo(name, key, tempo);
    }

    private static (string Key, double Tempo) LoadDefaultSingerAudioKeyAndTempo(string name, string fallbackKey, double fallbackTempo)
    {
        try
        {
            using var context = new Lyracist.Data.LyracistDbContext();
            var dbSinger = context.Singers.Include(s => s.AudioSettings).FirstOrDefault(s => s.Name == name);
            if (dbSinger?.AudioSettings != null)
            {
                string key = dbSinger.AudioSettings.Key != 0 ? dbSinger.AudioSettings.Key.ToString("+0;-0;0") : fallbackKey;
                double tempo = dbSinger.AudioSettings.Tempo > 0.1 && Math.Abs(dbSinger.AudioSettings.Tempo - 1.0) > 0.01
                    ? dbSinger.AudioSettings.Tempo
                    : fallbackTempo;
                return (key, tempo);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError(ex, "AddSinger: failed to load singer default key/tempo");
        }
        return (fallbackKey, fallbackTempo);
    }

    private bool TryAddAnonymousMusicRequest(AddSingerRequest req)
    {
        bool isAnonymousMusic = req.IsMusic &&
            (string.IsNullOrWhiteSpace(req.Name) ||
             string.Equals(req.Name, "Music Request", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(req.Name, "Music", StringComparison.OrdinalIgnoreCase));
        if (!isAnonymousMusic)
        {
            return false;
        }

        string displayName = string.IsNullOrWhiteSpace(req.Name) ? "Music Request" : req.Name;
        Rotation.Add(new Singer
        {
            Name = displayName,
            SongTitle = req.Title,
            Artist = req.Artist,
            Key = req.Key,
            Tempo = req.Tempo,
            Notes = req.Notes,
            Source = req.Source,
            ExternalLink = req.ExternalLink,
            DuetPartnerName = req.DuetPartner,
            IsMusic = true,
            IsSpecial = req.IsSpecial
        });

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
        return true;
    }

    private sealed record SingerDbStats(int Score, double AverageRating, int RatingCount, int TotalSongsSung);

    private static SingerDbStats LoadExistingSingerStats(string name)
    {
        try
        {
            using var context = new Lyracist.Data.LyracistDbContext();
            var dbSinger = context.Singers.FirstOrDefault(s => s.Name == name);
            if (dbSinger != null)
            {
                return new SingerDbStats(dbSinger.Score, dbSinger.AverageRating, dbSinger.RatingCount, dbSinger.TotalSongsSung);
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError(ex, "AddSinger: failed to load existing singer stats from database");
        }
        return new SingerDbStats(0, 0.0, 0, 0);
    }

    private bool TryUpdateExistingActiveSinger(AddSingerRequest req, SingerDbStats stats)
    {
        var existingSinger = Rotation.FirstOrDefault(s => !s.IsMusic && RotationHelpers.IsSameSingerName(s.Name, req.Name));
        if (existingSinger == null)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(req.DuetPartner))
        {
            existingSinger.DuetPartnerName = req.DuetPartner;
        }
        if (req.IsSpecial)
        {
            existingSinger.IsSpecial = true;
            RunRotationOrderChange(() => Lyracist.Shared.RotationHelpers.PromoteSpecialSingerToCurrent(Rotation, existingSinger));
        }
        if (!string.IsNullOrWhiteSpace(req.Title))
        {
            AssignOrQueueSongForExistingSinger(existingSinger, req, stats);
        }

        ResolveEstimatedPerformanceSeconds();
        RecalculateAllWaitsAndEstimations();
        _display.UpdateRotation([.. Rotation]);
        RotationStateChanged?.Invoke();
        return true;
    }

    private void AssignOrQueueSongForExistingSinger(Singer existingSinger, AddSingerRequest req, SingerDbStats stats)
    {
        if (string.IsNullOrWhiteSpace(existingSinger.SongTitle))
        {
            ApplyRequestAndStatsToSinger(existingSinger, req, stats);
            return;
        }

        if (!_pendingSingerSongs.TryGetValue(existingSinger.Name, out var list))
        {
            list = [];
            _pendingSingerSongs[existingSinger.Name] = list;
        }

        bool alreadyHasSong = RotationHelpers.IsSameSong(existingSinger.SongTitle, existingSinger.Artist, req.Title, req.Artist)
            || list.Any(p => RotationHelpers.IsSameSong(p.Title, p.Artist, req.Title, req.Artist));
        if (!alreadyHasSong)
        {
            list.Add(new PendingSong
            {
                Title = req.Title,
                Artist = req.Artist,
                Key = req.Key,
                Tempo = req.Tempo,
                Notes = req.Notes,
                Source = req.Source,
                ExternalLink = req.ExternalLink,
                IsMusic = req.IsMusic
            });
        }

        if (SelectedSinger != null && RotationHelpers.IsSameSingerName(SelectedSinger.Name, existingSinger.Name))
        {
            RefreshSelectedSingerQueue();
        }
    }

    private static void ApplyRequestAndStatsToSinger(Singer singer, AddSingerRequest req, SingerDbStats stats)
    {
        singer.SongTitle = req.Title;
        singer.Artist = req.Artist;
        singer.Key = req.Key;
        singer.Tempo = req.Tempo;
        singer.Notes = req.Notes;
        singer.Source = req.Source;
        singer.ExternalLink = req.ExternalLink;
        singer.Score = stats.Score;
        singer.AverageRating = stats.AverageRating;
        singer.RatingCount = stats.RatingCount;
        singer.TotalSongsSung = stats.TotalSongsSung;
        singer.IsMusic = req.IsMusic;
    }

    private bool TryReinstateInactiveSinger(AddSingerRequest req, SingerDbStats stats)
    {
        var inactiveSinger = InactiveSingers.FirstOrDefault(s => !s.IsMusic && RotationHelpers.IsSameSingerName(s.Name, req.Name));
        if (inactiveSinger == null)
        {
            return false;
        }

        inactiveSinger.IsInactive = false;
        inactiveSinger.DuetPartnerName = req.DuetPartner;
        inactiveSinger.IsSpecial = req.IsSpecial;
        ApplyRequestAndStatsToSinger(inactiveSinger, req, stats);

        InvalidateUndo(inactiveSinger);
        InactiveSingers.Remove(inactiveSinger);
        RotationHelpers.InsertNewSinger(Rotation, inactiveSinger);
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
        Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        ResolveEstimatedPerformanceSeconds();
        RecalculateAllWaitsAndEstimations();

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
        return true;
    }

    private void AddBrandNewRotationSinger(AddSingerRequest req, SingerDbStats stats)
    {
        Lyracist.Services.Database.SingerHistoryService.RestoreSinger(req.Name);

        if (NameFormatting.IsQualifyingDatabaseSingerName(req.Name))
        {
            PersistQualifyingSingerInBackground(req.Name);
        }

        var newSinger = new Singer
        {
            Name = req.Name,
            SongTitle = req.Title,
            Artist = req.Artist,
            Key = req.Key,
            Tempo = req.Tempo,
            Notes = req.Notes,
            Source = req.Source,
            ExternalLink = req.ExternalLink,
            DuetPartnerName = req.DuetPartner,
            Score = stats.Score,
            AverageRating = stats.AverageRating,
            RatingCount = stats.RatingCount,
            TotalSongsSung = stats.TotalSongsSung,
            IsMusic = req.IsMusic,
            IsSpecial = req.IsSpecial
        };
        RotationHelpers.InsertNewSinger(Rotation, newSinger);
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        ResolveEstimatedPerformanceSeconds();
        RecalculateAllWaitsAndEstimations();

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);

        if (!req.IsMusic && !req.IsSpecial)
        {
            WelcomeScreenService.Instance.Enabled = AppSettings.WelcomeScreenEnabled;
            WelcomeScreenService.Instance.Seconds = AppSettings.WelcomeScreenSeconds;
            WelcomeScreenService.Instance.TargetMonitorDevice = AppSettings.WelcomeScreenMonitor;
            WelcomeScreenService.Instance.SelectedDesign = AppSettings.WelcomeScreenDesign;
            WelcomeScreenService.Instance.TryWelcome(req.Name);
        }
    }

    private void PersistQualifyingSingerInBackground(string name)
    {
        System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                using var context = new Lyracist.Data.LyracistDbContext();
                if (context.Singers.Any(s => s.Name == name)) return;

                context.Singers.Add(new Lyracist.Data.Models.Singer { Name = name, JoinDate = System.DateTime.UtcNow });
                context.SaveChanges();
                Lyracist.Data.LyracistDbContext.EnsureAndSyncDedicatedSingersDatabase(mainDbIsAuthoritativeForProfiles: true);

                System.Windows.Application.Current?.Dispatcher.Invoke(LoadSingerNames);
            }
            catch (Exception ex)
            {
                AppLogger.LogError(ex, "AddSinger: failed to persist new singer to database");
            }
        });
    }

    [RelayCommand]
    private void AddSinger()
    {
        if (string.IsNullOrWhiteSpace(NewSingerName))
            return;

        AddSinger(
            NewSingerName,
            NewSingerSongTitle,
            NewSingerArtist,
            NewSingerKey,
            NewSingerNotes,
            duetPartner: NewDuetPartnerName,
            isSpecial: IsNewSingerSpecial);

        // Reset input properties
        NewSingerName = string.Empty;
        NewSingerSongTitle = string.Empty;
        NewSingerArtist = string.Empty;
        NewDuetPartnerName = string.Empty;
        NewSingerNotes = string.Empty;
        NewSingerKey = "0";
        IsNewSingerSpecial = false;
    }

    [RelayCommand]
    private async Task RemoveSinger()
    {
        if (SelectedSinger == null) return;

        var removed = SelectedSinger;
        string name = removed.Name;
        bool wasCurrent = removed.IsCurrent;

        PromoteNextAndDetachRemovedSinger(removed, wasCurrent);

        if (string.Equals(name, _mediaEngine.ActiveSingerName, StringComparison.OrdinalIgnoreCase))
        {
            await _mediaEngine.Stop();
        }

        SavePerformanceHistory(name, removed.SongTitle, removed.Artist, removed.Key, removed.Tempo, removed.Source, removed.ExternalLink);
        RecordPerformedSong(name, removed.SongTitle, removed.Artist, removed.Key, removed.DuetPartnerName, removed.Tempo);

        RequeueNextPendingSongIfAny(name);

        if (SelectedSinger != null && SelectedSinger.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        {
            RefreshSelectedSingerQueue();
        }

        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private void PromoteNextAndDetachRemovedSinger(Singer removed, bool wasCurrent)
    {
        Singer? nextCurrent = wasCurrent
            ? Lyracist.Shared.RotationHelpers.FindNextEligibleSinger(Rotation, removed, isLastRound: IsLastRound)
            : null;

        if (removed.IsRotationStart)
        {
            Lyracist.Shared.RotationHelpers.HandleSingerRetiredOrRemoved(Rotation, removed);
        }

        // Promote before removing: Rotation.Remove below fires CollectionChanged synchronously,
        // which KaraokeViewModel resyncs off of.
        if (wasCurrent && nextCurrent != null)
        {
            RunRotationOrderChange(() =>
                Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, nextCurrent, FloatCurrentSingerToTop, isLastRound: IsLastRound));
        }

        InvalidateUndo(removed);
        Rotation.Remove(removed);
        Lyracist.Shared.RotationHelpers.UnlinkSinger(Rotation, removed);
        RefreshLinkedPartnerNames();
        if (PendingLinkSinger == removed) PendingLinkSinger = null;
        Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
        SelectedSinger = null;

        if (wasCurrent)
        {
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        }
    }

    private void RequeueNextPendingSongIfAny(string singerName)
    {
        if (!_pendingSingerSongs.TryGetValue(singerName, out var list) || list.Count == 0) return;

        var nextSong = list[0];
        list.RemoveAt(0);

        Rotation.Add(new Singer
        {
            Name = singerName,
            SongTitle = nextSong.Title,
            Artist = nextSong.Artist,
            Key = nextSong.Key,
            Tempo = nextSong.Tempo,
            Notes = nextSong.Notes,
            Source = nextSong.Source,
            ExternalLink = nextSong.ExternalLink,
            IsMusic = nextSong.IsMusic
        });
    }

    [RelayCommand]
    private void MoveUp()
    {
        if (SelectedSinger == null)
            return;

        var singer = SelectedSinger;
        bool moved = false;
        RunRotationOrderChange(() =>
        {
            moved = Lyracist.Shared.RotationHelpers.MoveSingerUp(Rotation, singer, FloatCurrentSingerToTop);
            if (moved)
            {
                Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
            }
        });

        if (moved)
        {
            RefreshLinkedPartnerNames();
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
            SelectedSinger = singer;
            RotationStateChanged?.Invoke();
            _display.UpdateRotation([.. Rotation]);
        }
    }

    [RelayCommand]
    private void MoveDown()
    {
        if (SelectedSinger == null)
            return;

        var singer = SelectedSinger;
        bool moved = false;
        RunRotationOrderChange(() =>
        {
            moved = Lyracist.Shared.RotationHelpers.MoveSingerDown(Rotation, singer, FloatCurrentSingerToTop);
            if (moved)
            {
                Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
            }
        });

        if (moved)
        {
            RefreshLinkedPartnerNames();
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
            SelectedSinger = singer;
            RotationStateChanged?.Invoke();
            _display.UpdateRotation([.. Rotation]);
        }
    }

    [RelayCommand]
    private void MoveToTop()
    {
        if (SelectedSinger == null)
            return;

        MoveSingerToTop(SelectedSinger);
    }

    [RelayCommand]
    private void MoveSingerToTop(Singer singer)
    {
        if (singer == null)
            return;

        bool moved = false;
        RunRotationOrderChange(() =>
        {
            moved = Lyracist.Shared.RotationHelpers.MoveSingerToTop(Rotation, singer, FloatCurrentSingerToTop);
        });

        if (moved)
        {
            SelectedSinger = singer;
            RotationStateChanged?.Invoke();
            _display.UpdateRotation([.. Rotation]);
        }
    }

    [RelayCommand]
    private void MarkAsSinging()
    {
        if (SelectedSinger == null)
            return;

        _display.ShowRotationWindow();
        _display.HighlightSinger(SelectedSinger);
    }

    [RelayCommand]
    private void SaveRotation()
    {
        try
        {
            var activeSingers = Rotation
                .Concat(InactiveSingers)
                .Select(s => (s.Name, s.IsMusic))
                .ToList();

            var performances = SessionPerformedSongs
                .Select(p => (p.SingerName, p.DuetPartnerName, p.SongTitle, p.Artist, p.PerformedAt, IsMusic: false))
                .ToList();

            if (activeSingers.Count == 0 && performances.Count == 0)
            {
                System.Windows.MessageBox.Show(
                    "There are no singers in the rotation or performed songs in this session to save.",
                    "Nothing to Save",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Information);
                return;
            }

            string venueName = AppSettings.SelectedVenue;
            string csvPath = SavedRotationReportReader.SaveReportCsv(venueName, activeSingers, performances);
            _ = System.Threading.Tasks.Task.Run(() => Lyracist.Services.Database.SingerHistoryService.SyncFromSavedReportsAndCleanup())
                .ContinueWith(_ =>
                {
                    if (System.Windows.Application.Current?.Dispatcher != null)
                        System.Windows.Application.Current.Dispatcher.BeginInvoke(LoadSingerNames);
                    else
                        LoadSingerNames();
                });
            SavedRotationReportCreated?.Invoke();

            System.Windows.MessageBox.Show(
                $"Rotation list saved to:\n{csvPath}",
                "Rotation Saved",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            AppLogger.LogError(ex, "RotationViewModel.SaveRotation");
            System.Windows.MessageBox.Show(
                $"Failed to save rotation list:\n{ex.Message}",
                "Save Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ClearRotation()
    {
        Rotation.Clear();
        WelcomeScreenService.Instance.ResetTonight();
        SelectedSinger = null;
        Core.Helpers.AppSettings.ClearScaryokeSpinHistory();
        RotationCleared?.Invoke();

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    [RelayCommand]
    private void PrintRequestSlips()
    {
        var win = new Lyracist.Windows.RequestSlipsWindow(
            AppSettings.SelectedVenue,
            AppSettings.DjName,
            $"http://{LocalNetworkHelper.GetLocalIPv4()}:{AppSettings.TabletPort}/request");
        if (System.Windows.Application.Current?.MainWindow != null && System.Windows.Application.Current.MainWindow != win)
        {
            win.Owner = System.Windows.Application.Current.MainWindow;
        }
        win.ShowDialog();
    }

    [RelayCommand]
    private void OpenSchedulePosterMaker()
    {
        PromoPrintUtility.ShowSchedulePosterDialog(
            System.Windows.Application.Current?.MainWindow,
            AppSettings.DjName,
            AppSettings.SelectedVenue,
            AppSettings.Venues);
    }

    public Singer? GetCurrentSinger()
    {
        return Lyracist.Shared.RotationHelpers.GetCurrentSinger(Rotation)
               ?? Rotation.FirstOrDefault(s => s.IsCurrent && !s.IsInactive && !s.IsPaused && !s.IsSkipped && (!IsLastRound || !s.HasSungInLastRound))
               ?? Rotation.FirstOrDefault(s => !s.IsInactive && !s.IsPaused && !s.IsSkipped && (!IsLastRound || !s.HasSungInLastRound));
    }

    public Singer? GetNextSinger()
    {
        var current = GetCurrentSinger();
        return Lyracist.Shared.RotationHelpers.FindNextEligibleSinger(Rotation, current, isLastRound: IsLastRound);
    }

    [RelayCommand]
    public void SkipCurrentSinger()
    {
        var current = GetCurrentSinger();
        if (current == null) return;

        RunRotationOrderChange(() =>
            Lyracist.Shared.RotationHelpers.AdvanceRotationAfterFinished(Rotation, current, FloatCurrentSingerToTop, isLastRound: IsLastRound));

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    [RelayCommand]
    private void SetCurrentSinger(Singer singer)
    {
        if (singer == null)
            return;

        RunRotationOrderChange(() =>
            Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound));

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    public event Action<Singer>? SingerPhoneBuzzed;

    [RelayCommand]
    private void BuzzSinger(Singer? singer)
    {
        if (singer == null || singer.IsMusic || string.IsNullOrWhiteSpace(singer.Name))
            return;

        SingerPhoneBuzzed?.Invoke(singer);
    }

    [RelayCommand]
    private void SetRotationStartSinger(Singer singer)
    {
        if (singer == null)
            return;

        RunRotationOrderChange(() =>
        {
            Lyracist.Shared.RotationHelpers.ToggleRotationStartSinger(Rotation, singer);
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        });

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private sealed class FinishedTurnSnapshot
    {
        public required Singer Singer { get; init; }
        public int PreviousIndex { get; init; }
        public string SongTitle { get; init; } = string.Empty;
        public string Artist { get; init; } = string.Empty;
        public string Key { get; init; } = "0";
        public double Tempo { get; init; } = 1.0;
        public string Notes { get; init; } = string.Empty;
        public string Source { get; init; } = DefaultLocalSource;
        public string ExternalLink { get; init; } = string.Empty;
        public string DuetPartnerName { get; init; } = string.Empty;
        public bool IsMusic { get; init; }
        public bool IsSpecial { get; init; }
        public bool HasSungInLastRound { get; init; }
        public int CompletedCount { get; init; }
        public int TotalSongsSung { get; init; }
        public string? ScaryokeCategory { get; init; }
        public string? ScaryokeColor { get; init; }
        public PendingSong? PoppedPendingSong { get; init; }
        public PerformedSong? RecordedSessionSong { get; init; }
    }

    private FinishedTurnSnapshot? _lastFinishedTurn;

    public bool CanUndoLastFinish => _lastFinishedTurn != null;

    /// <summary>
    /// Forgets the saved turn when the rotation is cleared, or when the DJ removes or retires that
    /// singer, so Undo can't bring back someone who was deliberately taken out.
    /// </summary>
    private void InvalidateUndo(Singer? singer = null)
    {
        if (_lastFinishedTurn == null || (singer != null && _lastFinishedTurn.Singer != singer)) return;
        _lastFinishedTurn = null;
        OnPropertyChanged(nameof(CanUndoLastFinish));
    }

    // Removes the history written when the undone turn finished, so redoing it isn't counted twice.
    private static void RevertPerformanceHistory(string name, string title, string artist)
    {
        Lyracist.Services.Database.SingerHistoryService.QueueHistoryWrite(() =>
        {
            Lyracist.Services.Database.SingerHistoryService.RevertCompletedPerformance(name, title, artist);

            if (!Lyracist.Services.Database.SingerHistoryService.IsEligibleDatabaseSinger(name)) return;

            string cleanName = NameFormatting.CleanSingerName(name);
            using var context = new Lyracist.Data.LyracistDbContext();
            var dbSinger = context.Singers.FirstOrDefault(s => string.Equals(s.Name, cleanName, StringComparison.OrdinalIgnoreCase));
            var dbSong = context.Songs.FirstOrDefault(s => s.Title == title && s.Artist == artist);
            if (dbSinger == null || dbSong == null) return;

            var latest = context.RotationEntries
                .Where(e => e.SingerId == dbSinger.SingerId && e.SongId == dbSong.SongId && e.Status == "Finished")
                .OrderByDescending(e => e.TimestampAdded)
                .FirstOrDefault();
            if (latest != null)
            {
                context.RotationEntries.Remove(latest);
                context.SaveChanges();
            }
        });
    }

    [RelayCommand]
    public void UndoLastFinish()
    {
        if (_lastFinishedTurn == null) return;
        var snap = _lastFinishedTurn;
        _lastFinishedTurn = null;
        OnPropertyChanged(nameof(CanUndoLastFinish));

        var singer = snap.Singer;
        InactiveSingers.Remove(singer);

        if (snap.PoppedPendingSong != null)
        {
            if (!_pendingSingerSongs.TryGetValue(singer.Name, out var list))
            {
                list = [];
                _pendingSingerSongs[singer.Name] = list;
            }
            list.Insert(0, snap.PoppedPendingSong);
        }

        singer.SongTitle = snap.SongTitle;
        singer.Artist = snap.Artist;
        singer.Key = snap.Key;
        singer.Tempo = snap.Tempo;
        singer.Notes = snap.Notes;
        singer.Source = snap.Source;
        singer.ExternalLink = snap.ExternalLink;
        singer.DuetPartnerName = snap.DuetPartnerName;
        singer.IsMusic = snap.IsMusic;
        singer.IsSpecial = snap.IsSpecial;
        singer.IsInactive = false;
        singer.HasSungInLastRound = snap.HasSungInLastRound;
        singer.CompletedCount = snap.CompletedCount;
        singer.TotalSongsSung = snap.TotalSongsSung;
        singer.ScaryokeCategory = snap.ScaryokeCategory;
        singer.ScaryokeColor = snap.ScaryokeColor;

        if (!snap.IsMusic)
        {
            RevertPerformanceHistory(singer.Name, snap.SongTitle, snap.Artist);
        }

        if (snap.RecordedSessionSong != null && SessionPerformedSongs.Contains(snap.RecordedSessionSong))
        {
            SessionPerformedSongs.Remove(snap.RecordedSessionSong);
            OnPropertyChanged(nameof(SessionPerformedSongsText));
        }

        RunRotationOrderChange(() =>
        {
            int targetIdx = Math.Clamp(snap.PreviousIndex, 0, Rotation.Count);
            int curIdx = Rotation.IndexOf(singer);
            if (curIdx < 0)
            {
                Rotation.Insert(targetIdx, singer);
            }
            else if (curIdx != targetIdx)
            {
                Lyracist.Shared.RotationHelpers.MoveSingerInList(Rotation, curIdx, Math.Clamp(snap.PreviousIndex, 0, Rotation.Count - 1));
            }

            Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound);
        });

        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        if (SelectedSinger != null && SelectedSinger.Name.Equals(singer.Name, StringComparison.OrdinalIgnoreCase))
        {
            RefreshSelectedSingerQueue();
        }
        ResolveEstimatedPerformanceSeconds();
        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private FinishedTurnSnapshot CaptureTurnSnapshot(Singer singer, int previousIdx, bool isMusic, bool isSpecial, PendingSong? poppedPending = null, PerformedSong? recordedSession = null) => new()
    {
        Singer = singer,
        PreviousIndex = previousIdx,
        SongTitle = singer.SongTitle,
        Artist = singer.Artist,
        Key = singer.Key,
        Tempo = singer.Tempo,
        Notes = singer.Notes,
        Source = singer.Source,
        ExternalLink = singer.ExternalLink,
        DuetPartnerName = singer.DuetPartnerName,
        IsMusic = isMusic,
        IsSpecial = isSpecial,
        HasSungInLastRound = singer.HasSungInLastRound,
        CompletedCount = singer.CompletedCount,
        TotalSongsSung = singer.TotalSongsSung,
        ScaryokeCategory = singer.ScaryokeCategory,
        ScaryokeColor = singer.ScaryokeColor,
        PoppedPendingSong = poppedPending,
        RecordedSessionSong = recordedSession
    };

    [RelayCommand]
    private void DoneSinger(Singer singer)
    {
        if (singer == null) return;

        int previousIdx = Math.Max(0, Rotation.IndexOf(singer));
        if (singer.IsMusic)
        {
            CompleteMusicItemTurn(singer, previousIdx);
            return;
        }

        var priorSnap = CaptureTurnSnapshot(singer, previousIdx, isMusic: false, isSpecial: singer.IsSpecial);
        if (IsLastRound)
        {
            singer.HasSungInLastRound = true;
        }

        singer.CompletedCount = Math.Min(singer.CompletedCount + 1, 10);
        singer.TotalSongsSung++;

        SavePerformanceHistory(singer.Name, singer.SongTitle, singer.Artist, singer.Key, singer.Tempo, singer.Source, singer.ExternalLink);
        RecordPerformedSong(singer.Name, singer.SongTitle, singer.Artist, singer.Key, singer.DuetPartnerName, singer.Tempo);
        PerformedSong? recordedSession = SessionPerformedSongs.LastOrDefault();

        singer.DuetPartnerName = string.Empty;
        singer.ScaryokeCategory = null;
        singer.ScaryokeColor = null;

        RunRotationOrderChange(() =>
            Lyracist.Shared.RotationHelpers.AdvanceRotationAfterFinished(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound));

        if (priorSnap.IsSpecial || singer.IsSpecial)
        {
            RetireSpecialPerformerAfterDone(singer, priorSnap, recordedSession);
            return;
        }

        PendingSong? poppedPending = AdvanceOrClearSingerSong(singer);
        _lastFinishedTurn = CloneSnapshotWithOutcome(priorSnap, isSpecial: false, poppedPending, recordedSession);
        OnPropertyChanged(nameof(CanUndoLastFinish));

        if (SelectedSinger != null && SelectedSinger.Name.Equals(singer.Name, StringComparison.OrdinalIgnoreCase))
        {
            RefreshSelectedSingerQueue();
        }

        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        ResolveEstimatedPerformanceSeconds();
        Lyracist.Shared.RotationHelpers.RecalculateEstimatedWaits(Rotation, isLastRound: IsLastRound, defaultEstimatedPerformanceSeconds: AppSettings.DefaultSongLengthMinutes * 60.0, enabled: AppSettings.ShowEstimatedWaitTime);

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private static FinishedTurnSnapshot CloneSnapshotWithOutcome(FinishedTurnSnapshot prior, bool isSpecial, PendingSong? poppedPending, PerformedSong? recordedSession) => new()
    {
        Singer = prior.Singer,
        PreviousIndex = prior.PreviousIndex,
        SongTitle = prior.SongTitle,
        Artist = prior.Artist,
        Key = prior.Key,
        Tempo = prior.Tempo,
        Notes = prior.Notes,
        Source = prior.Source,
        ExternalLink = prior.ExternalLink,
        DuetPartnerName = prior.DuetPartnerName,
        IsMusic = prior.IsMusic,
        IsSpecial = isSpecial,
        HasSungInLastRound = prior.HasSungInLastRound,
        CompletedCount = prior.CompletedCount,
        TotalSongsSung = prior.TotalSongsSung,
        ScaryokeCategory = prior.ScaryokeCategory,
        ScaryokeColor = prior.ScaryokeColor,
        PoppedPendingSong = poppedPending,
        RecordedSessionSong = recordedSession
    };

    private void CompleteMusicItemTurn(Singer singer, int previousIdx)
    {
        _lastFinishedTurn = CaptureTurnSnapshot(singer, previousIdx, isMusic: true, isSpecial: singer.IsSpecial);
        OnPropertyChanged(nameof(CanUndoLastFinish));

        RunRotationOrderChange(() =>
            Lyracist.Shared.RotationHelpers.AdvanceRotationAfterFinished(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound));
        Rotation.Remove(singer);
        Lyracist.Shared.RotationHelpers.UnlinkSinger(Rotation, singer);
        if (PendingLinkSinger == singer) PendingLinkSinger = null;
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        ResolveEstimatedPerformanceSeconds();
        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private void RetireSpecialPerformerAfterDone(Singer singer, FinishedTurnSnapshot priorSnap, PerformedSong? recordedSession)
    {
        _lastFinishedTurn = CloneSnapshotWithOutcome(priorSnap, isSpecial: true, poppedPending: null, recordedSession);
        OnPropertyChanged(nameof(CanUndoLastFinish));

        Rotation.Remove(singer);
        if (!InactiveSingers.Contains(singer))
        {
            InactiveSingers.Add(singer);
        }
        Lyracist.Shared.RotationHelpers.UnlinkSinger(Rotation, singer);
        if (PendingLinkSinger == singer) PendingLinkSinger = null;
        Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        ResolveEstimatedPerformanceSeconds();
        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private PendingSong? AdvanceOrClearSingerSong(Singer singer)
    {
        if (_pendingSingerSongs.TryGetValue(singer.Name, out var list) && list.Count > 0)
        {
            var nextSong = list[0];
            list.RemoveAt(0);

            singer.SongTitle = nextSong.Title;
            singer.Artist = nextSong.Artist;
            singer.Key = nextSong.Key;
            singer.Tempo = nextSong.Tempo;
            singer.Notes = nextSong.Notes;
            singer.Source = nextSong.Source;
            singer.ExternalLink = nextSong.ExternalLink;
            singer.IsMusic = nextSong.IsMusic;
            return nextSong;
        }

        singer.SongTitle = string.Empty;
        singer.Artist = string.Empty;
        singer.Key = "0";
        singer.Tempo = 1.0;
        singer.ExternalLink = string.Empty;
        singer.Source = DefaultLocalSource;
        return null;
    }

    /// <summary>
    /// Singer the DJ has clicked "Link" on, waiting for a second click on the singer to link them
    /// with. Null when no link is pending.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingLinkSinger))]
    private Singer? _pendingLinkSinger;

    public bool HasPendingLinkSinger => PendingLinkSinger != null;

    [RelayCommand]
    private void CancelPendingLink() => PendingLinkSinger = null;

    /// <summary>
    /// Two-click linking: clicking "Link" on a singer with nothing pending arms it as the pending
    /// half of a pair; clicking a second (different) singer completes the link. Clicking the pending
    /// singer again cancels. Clicking an already-linked singer unlinks it instead. See
    /// <see cref="Lyracist.Shared.RotationHelpers.LinkSingers{T}"/>/<see cref="Lyracist.Shared.RotationHelpers.UnlinkSinger{T}"/>.
    /// </summary>
    [RelayCommand]
    private void ToggleLinkSinger(Singer singer)
    {
        if (singer == null) return;

        if (singer.IsLinked)
        {
            Lyracist.Shared.RotationHelpers.UnlinkSinger(Rotation, singer);
            RefreshLinkedPartnerNames();
            if (PendingLinkSinger == singer) PendingLinkSinger = null;
            RotationStateChanged?.Invoke();
            _display.UpdateRotation([.. Rotation]);
            return;
        }

        if (PendingLinkSinger == null)
        {
            PendingLinkSinger = singer;
            return;
        }

        if (PendingLinkSinger == singer)
        {
            PendingLinkSinger = null;
            return;
        }

        Lyracist.Shared.RotationHelpers.LinkSingers(Rotation, PendingLinkSinger, singer);
        RefreshLinkedPartnerNames();
        PendingLinkSinger = null;

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    /// <summary>
    /// Refreshes every linked singer's <see cref="Singer.LinkedPartnerName"/> display convenience
    /// from the current rotation. Name isn't part of the shared IRotationSinger interface, so this
    /// lookup has to happen here rather than in RotationHelpers - call it after anything that could
    /// change link state, rotation membership, or a linked singer's Name.
    /// </summary>
    private void RefreshLinkedPartnerNames()
    {
        foreach (var s in Rotation)
        {
            if (s.LinkedSingerId.HasValue)
            {
                var partner = Rotation.FirstOrDefault(p => p.Id == s.LinkedSingerId.Value);
                s.LinkedPartnerName = partner?.Name ?? string.Empty;
            }
            else if (!string.IsNullOrEmpty(s.LinkedPartnerName))
            {
                s.LinkedPartnerName = string.Empty;
            }
        }
    }

    /// <summary>
    /// Resolves each queued singer's <see cref="Singer.EstimatedPerformanceSeconds"/> (known song
    /// duration + 30s) from the library in a single batched lookup, so
    /// <see cref="Lyracist.Shared.RotationHelpers.RecalculateEstimatedWaits{T}"/> has fresh data
    /// every time it runs. A singer whose song isn't found in the library (or has no song queued)
    /// is left at 0, which RecalculateEstimatedWaits treats as "unknown" and falls back on its
    /// default per-song estimate for.
    /// </summary>
    private void ResolveEstimatedPerformanceSeconds()
    {
        var titles = Rotation
            .Where(s => !string.IsNullOrWhiteSpace(s.SongTitle))
            .Select(s => s.SongTitle)
            .Distinct()
            .ToList();

        if (titles.Count == 0) return;

        try
        {
            using var context = new Lyracist.Data.LyracistDbContext();
            var durationLookup = context.Songs
                .Where(s => titles.Contains(s.Title) && s.Duration > 0)
                .Select(s => new { s.Title, s.Artist, s.Duration })
                .AsEnumerable()
                .GroupBy(s => (s.Title, s.Artist))
                .ToDictionary(g => g.Key, g => g.First().Duration);

            foreach (var singer in Rotation)
            {
                if (durationLookup.TryGetValue((singer.SongTitle, singer.Artist), out double duration))
                {
                    singer.EstimatedPerformanceSeconds = duration + 30.0;
                }
                else
                {
                    singer.EstimatedPerformanceSeconds = 0;
                }
            }
        }
        catch (System.Exception ex)
        {
            AppLogger.LogError(ex, "ResolveEstimatedPerformanceSeconds: failed to resolve song durations for wait-time estimate");
        }
    }

    [RelayCommand]
    private void EditSinger(Singer singer)
    {
        if (singer == null) return;

        string oldName = singer.Name;

        var window = App.AppHost.Services.GetRequiredService<Lyracist.Windows.EditSingerWindow>();
        window.ViewModel.Load(singer);
        window.Owner = System.Windows.Application.Current.MainWindow;
        if (window.ShowDialog() != true)
        {
            return;
        }

        if (!singer.Name.Equals(oldName, StringComparison.OrdinalIgnoreCase)
            && SelectedSinger != null && SelectedSinger.Name.Equals(oldName, StringComparison.OrdinalIgnoreCase))
        {
            RefreshSelectedSingerQueue();
        }

        // A renamed singer's partner (if any) displays LinkedPartnerName as a plain string
        // snapshot, not a live lookup - refresh it so the partner's badge doesn't go stale.
        if (!singer.Name.Equals(oldName, StringComparison.OrdinalIgnoreCase))
        {
            RefreshLinkedPartnerNames();
        }

        Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    [RelayCommand]
    public void ClearLastRoundDone(Singer? singer) => SetLastRoundDone(singer, false);

    [RelayCommand]
    public void ToggleLastRoundDone(Singer? singer) => SetLastRoundDone(singer, singer?.HasSungInLastRound != true);

    private void SetLastRoundDone(Singer? singer, bool done)
    {
        if (singer == null) return;
        singer.HasSungInLastRound = done;
        Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    [RelayCommand]
    private async Task TogglePauseSinger(Singer singer)
    {
        if (singer == null || singer.IsInactive) return;

        bool pausing = !singer.IsPaused;
        bool wasCurrent = pausing && singer.IsCurrent;

        RunRotationOrderChange(() => ApplyPauseStateTransition(singer, pausing, wasCurrent));
        RefreshLinkedPartnerNames();

        if (singer.IsPaused && string.Equals(singer.Name, _mediaEngine.ActiveSingerName, StringComparison.OrdinalIgnoreCase))
        {
            await _mediaEngine.Pause();
        }

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private void ApplyPauseStateTransition(Singer singer, bool pausing, bool wasCurrent)
    {
        if (pausing && singer.IsRotationStart)
        {
            Lyracist.Shared.RotationHelpers.HandleSingerRetiredOrRemoved(Rotation, singer);
        }

        Singer? nextCurrent = wasCurrent
            ? Lyracist.Shared.RotationHelpers.FindNextEligibleSinger(Rotation, singer, isLastRound: IsLastRound)
            : null;

        singer.IsPaused = pausing;

        if (wasCurrent)
        {
            DemotePausedCurrentSinger(singer, nextCurrent);
        }
        else if (CanPromoteUnpausedSinger(singer, pausing))
        {
            Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound);
        }

        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
    }

    private void DemotePausedCurrentSinger(Singer singer, Singer? nextCurrent)
    {
        singer.IsCurrent = false;
        if (nextCurrent != null)
        {
            Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, nextCurrent, FloatCurrentSingerToTop, isLastRound: IsLastRound);
        }

        if (!FloatCurrentSingerToTop) return;

        int oldIndex = Rotation.IndexOf(singer);
        if (oldIndex >= 0 && oldIndex < Rotation.Count - 1)
        {
            Rotation.Move(oldIndex, Rotation.Count - 1);
        }
    }

    private bool CanPromoteUnpausedSinger(Singer singer, bool pausing) =>
        !pausing && !singer.IsSkipped && (!IsLastRound || !singer.HasSungInLastRound)
        && Lyracist.Shared.RotationHelpers.GetCurrentSinger(Rotation) == null;

    [RelayCommand]
    private void ToggleSkipSinger(Singer singer)
    {
        if (singer == null) return;
        singer.IsSkipped = !singer.IsSkipped;

        // If the singer was currently singing and is now skipped, advance rotation to the next eligible singer
        if (singer.IsSkipped && singer.IsCurrent)
        {
            RunRotationOrderChange(() =>
                Lyracist.Shared.RotationHelpers.AdvanceRotationAfterFinished(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound));
        }
        else
        {
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
            RecalculateAllWaitsAndEstimations();
        }

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    [RelayCommand]
    private void ToggleSpecialSinger(Singer singer)
    {
        if (singer == null) return;
        singer.IsSpecial = !singer.IsSpecial;
        if (singer.IsSpecial)
        {
            RotationHelpers.PromoteSpecialSingerToCurrent(Rotation, singer);
            Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
            RefreshLinkedPartnerNames();
            RecalculateAllWaitsAndEstimations();
        }
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    [RelayCommand]
    private async Task ToggleInactiveSinger(Singer singer)
    {
        if (singer == null) return;

        if (singer.IsInactive)
        {
            ReactivateSingerFromInactiveList(singer);
        }
        else
        {
            await DeactivateActiveSingerAsync(singer);
        }

        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private void ReactivateSingerFromInactiveList(Singer singer)
    {
        singer.IsInactive = false;
        InactiveSingers.Remove(singer);
        Rotation.Add(singer);
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
        Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
    }

    private async Task DeactivateActiveSingerAsync(Singer singer)
    {
        bool wasCurrent = singer.IsCurrent;
        Singer? nextCurrent = wasCurrent
            ? Lyracist.Shared.RotationHelpers.FindNextEligibleSinger(Rotation, singer, isLastRound: IsLastRound)
            : null;

        if (singer.IsRotationStart)
        {
            Lyracist.Shared.RotationHelpers.HandleSingerRetiredOrRemoved(Rotation, singer);
        }

        singer.IsInactive = true;
        if (wasCurrent)
        {
            singer.IsCurrent = false;
            if (nextCurrent != null)
            {
                RunRotationOrderChange(() =>
                    Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, nextCurrent, FloatCurrentSingerToTop, isLastRound: IsLastRound));
            }
        }

        InvalidateUndo(singer);
        Rotation.Remove(singer);
        if (PendingLinkSinger == singer) PendingLinkSinger = null;
        Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        InactiveSingers.Add(singer);

        if (string.Equals(singer.Name, _mediaEngine.ActiveSingerName, StringComparison.OrdinalIgnoreCase))
        {
            await _mediaEngine.Stop();
        }

        if (wasCurrent)
        {
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        }
    }

    [RelayCommand]
    private void DeleteInactiveSinger(Singer singer)
    {
        if (singer == null) return;
        InvalidateUndo(singer);
        InactiveSingers.Remove(singer);
        Lyracist.Shared.RotationHelpers.UnlinkSinger(Rotation, singer);
        if (PendingLinkSinger == singer) PendingLinkSinger = null;
        RefreshLinkedPartnerNames();

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    [RelayCommand]
    private void MovePendingSongUp(PendingSong song)
    {
        if (SelectedSinger == null || song == null) return;
        if (_pendingSingerSongs.TryGetValue(SelectedSinger.Name, out var queue))
        {
            int index = queue.IndexOf(song);
            if (index > 0)
            {
                queue.RemoveAt(index);
                queue.Insert(index - 1, song);
                RefreshSelectedSingerQueue();
                RotationStateChanged?.Invoke();
            }
        }
    }

    [RelayCommand]
    private void MovePendingSongDown(PendingSong song)
    {
        if (SelectedSinger == null || song == null) return;
        if (_pendingSingerSongs.TryGetValue(SelectedSinger.Name, out var queue))
        {
            int index = queue.IndexOf(song);
            if (index >= 0 && index < queue.Count - 1)
            {
                queue.RemoveAt(index);
                queue.Insert(index + 1, song);
                RefreshSelectedSingerQueue();
                RotationStateChanged?.Invoke();
            }
        }
    }

    [RelayCommand]
    private void RemovePendingSong(PendingSong song)
    {
        if (SelectedSinger == null || song == null) return;
        if (_pendingSingerSongs.TryGetValue(SelectedSinger.Name, out var queue))
        {
            queue.Remove(song);
            RefreshSelectedSingerQueue();
            RotationStateChanged?.Invoke();
        }
    }

    public bool MoveSingerToPosition(Singer singer, int targetIndex)
    {
        if (singer == null || Rotation.Count == 0) return false;

        bool moved = false;
        RunRotationOrderChange(() =>
        {
            moved = Lyracist.Shared.RotationHelpers.MoveSingerToIndex(Rotation, singer, targetIndex, FloatCurrentSingerToTop);
        });

        if (moved)
        {
            SelectedSinger = singer;
            NotifyRotationReordered();
        }
        return moved;
    }

    public void NotifyRotationReordered()
    {
        // A manual drag/drop reorder could have dropped a singer between a linked pair (or dragged
        // one half of a pair away from the other) - snap the pair back adjacent before notifying.
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
        if (FloatCurrentSingerToTop)
        {
            Lyracist.Shared.RotationHelpers.FloatCurrentSingerToTop(Rotation);
        }

        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

    private static void SavePerformanceHistory(string name, string title, string artist, string key = "0", double tempo = 1.0, string source = DefaultLocalSource, string link = "")
    {
        if (string.IsNullOrEmpty(name)) return;
        string activeVenue = AppSettings.SelectedVenue;

        Lyracist.Services.Database.SingerHistoryService.QueueHistoryWrite(() =>
        {
            try
            {
                Lyracist.Services.Database.SingerHistoryService.RecordCompletedPerformance(
                    name, title, artist, activeVenue, key, tempo, source, link, incrementTotalSongs: true);

                if (Lyracist.Services.Database.SingerHistoryService.IsEligibleDatabaseSinger(name))
                {
                    PersistFinishedRotationEntry(name, title, artist, key, tempo);
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(ex, "SavePerformanceHistory: failed to save performance history to database");
            }
        });
    }

    private static void PersistFinishedRotationEntry(string name, string title, string artist, string key, double tempo)
    {
        string cleanName = NameFormatting.CleanSingerName(name);
        using var context = new Lyracist.Data.LyracistDbContext();
        var dbSinger = context.Singers.FirstOrDefault(s => EF.Functions.Collate(s.Name, "NOCASE") == cleanName);
        if (dbSinger == null) return;

        var dbSong = EnsureSongEntityForHistory(context, title, artist);
        if (dbSong != null)
        {
            context.RotationEntries.Add(new Lyracist.Data.Models.RotationEntry
            {
                SingerId = dbSinger.SingerId,
                SongId = dbSong.SongId,
                Status = "Finished",
                RequestedKey = ParseRequestedKey(key),
                RequestedTempo = tempo <= 0 ? 1.0 : tempo,
                TimestampAdded = System.DateTime.UtcNow
            });
            context.SaveChanges();
        }
    }

    private static Lyracist.Data.Models.Song? EnsureSongEntityForHistory(Lyracist.Data.LyracistDbContext context, string title, string artist)
    {
        var dbSong = context.Songs.FirstOrDefault(s => s.Title == title && s.Artist == artist);
        if (dbSong == null && !string.IsNullOrEmpty(title))
        {
            dbSong = new Lyracist.Data.Models.Song
            {
                Title = title,
                Artist = artist,
                IsKaraoke = true,
                FilePath = "External"
            };
            context.Songs.Add(dbSong);
            context.SaveChanges();
        }
        return dbSong;
    }

    private static int ParseRequestedKey(string? key) =>
        !string.IsNullOrWhiteSpace(key) && int.TryParse(key.TrimStart('+'), out int parsedKey) ? parsedKey : 0;
}