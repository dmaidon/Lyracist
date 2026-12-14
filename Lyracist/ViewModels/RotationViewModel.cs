// Edited on Dec 14, 2026 @ 16:22:00 -> Keep SingerNames synced with dedicated singers database, sorted/filtered cleanly, and refreshed after SaveRotation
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
    private string _source = "Local";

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

    [ObservableProperty]
    private bool _floatCurrentSingerToTop = true;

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
                .ToList()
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

    public void AddSinger(string name, string title, string artist, string key, string notes, string source = "Local", string externalLink = "", string duetPartner = "", bool isMusic = false, double tempo = 1.0, bool isSpecial = false)
    {
        string cleanedName = NameFormatting.CleanSingerName(name);
        if (!string.IsNullOrWhiteSpace(cleanedName))
        {
            name = cleanedName;
        }
        else if (string.Equals(name?.Trim(), "New Singer", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        name = NameFormatting.ProperCase(name);
        duetPartner = NameFormatting.ProperCase(duetPartner);
        title = NameFormatting.ProperCase(title);
        artist = NameFormatting.ProperCase(artist);

        // Auto-recall key and tempo if not explicitly customized
        if (!isMusic && (string.IsNullOrWhiteSpace(key) || key == "0") && Math.Abs(tempo - 1.0) < 0.001 && !string.IsNullOrWhiteSpace(title))
        {
            var recalled = Lyracist.Services.Database.SingerHistoryService.GetSongHistory(name, title, artist);
            if (recalled.HasValue)
            {
                key = recalled.Value.Key;
                tempo = recalled.Value.Tempo;
            }
            else
            {
                try
                {
                    using var context = new Lyracist.Data.LyracistDbContext();
                    var dbSinger = context.Singers.Include(s => s.AudioSettings).FirstOrDefault(s => s.Name == name);
                    if (dbSinger?.AudioSettings != null)
                    {
                        if (dbSinger.AudioSettings.Key != 0)
                            key = dbSinger.AudioSettings.Key.ToString("+0;-0;0");
                        if (dbSinger.AudioSettings.Tempo > 0.1 && Math.Abs(dbSinger.AudioSettings.Tempo - 1.0) > 0.01)
                            tempo = dbSinger.AudioSettings.Tempo;
                    }
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(ex, "AddSinger: failed to load singer default key/tempo");
                }
            }
        }

        bool isAnonymousMusic = isMusic && (string.IsNullOrWhiteSpace(name) || string.Equals(name, "Music Request", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "Music", StringComparison.OrdinalIgnoreCase));
        if (isAnonymousMusic)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                name = "Music Request";
            }
            Rotation.Add(new Singer
            {
                Name = name,
                SongTitle = title,
                Artist = artist,
                Key = key,
                Tempo = tempo,
                Notes = notes,
                Source = source,
                ExternalLink = externalLink,
                DuetPartnerName = duetPartner,
                Score = 0,
                AverageRating = 0,
                RatingCount = 0,
                TotalSongsSung = 0,
                IsMusic = true,
                IsSpecial = isSpecial
            });

            RotationStateChanged?.Invoke();
            _display.UpdateRotation([.. Rotation]);
            return;
        }

        // Save to singer song history database with key, tempo, and active venue (without incrementing completed count yet)
        string activeVenue = AppSettings.SelectedVenue;
        System.Threading.Tasks.Task.Run(() =>
        {
            Lyracist.Services.Database.SingerHistoryService.SaveHistory(name, title, artist, source, externalLink, key, tempo, activeVenue, incrementTimesPerformed: false);
        });

        int score = 0;
        double avgRating = 0.0;
        int ratingCount = 0;
        int totalSongsSung = 0;
        try
        {
            using var context = new Lyracist.Data.LyracistDbContext();
            var dbSinger = context.Singers.FirstOrDefault(s => s.Name == name);
            if (dbSinger != null)
            {
                score = dbSinger.Score;
                avgRating = dbSinger.AverageRating;
                ratingCount = dbSinger.RatingCount;
                totalSongsSung = dbSinger.TotalSongsSung;
            }
        }
        catch (Exception ex)
        {
            AppLogger.LogError(ex, "AddSinger: failed to load existing singer stats from database");
        }

        // First, check if singer already exists in active rotation:
        var existingSinger = Rotation.FirstOrDefault(s => !s.IsMusic && RotationHelpers.IsSameSingerName(s.Name, name));
        if (existingSinger != null)
        {
            if (!string.IsNullOrWhiteSpace(duetPartner))
            {
                existingSinger.DuetPartnerName = duetPartner;
            }
            if (isSpecial)
            {
                existingSinger.IsSpecial = true;
                RunRotationOrderChange(() =>
                    Lyracist.Shared.RotationHelpers.PromoteSpecialSingerToCurrent(Rotation, existingSinger));
            }

            if (!string.IsNullOrWhiteSpace(title))
            {
                if (string.IsNullOrWhiteSpace(existingSinger.SongTitle))
                {
                    existingSinger.SongTitle = title;
                    existingSinger.Artist = artist;
                    existingSinger.Key = key;
                    existingSinger.Tempo = tempo;
                    existingSinger.Notes = notes;
                    existingSinger.Source = source;
                    existingSinger.ExternalLink = externalLink;
                    existingSinger.Score = score;
                    existingSinger.AverageRating = avgRating;
                    existingSinger.RatingCount = ratingCount;
                    existingSinger.TotalSongsSung = totalSongsSung;
                    existingSinger.IsMusic = isMusic;
                }
                else
                {
                    // Buffer/queue the song request for this singer
                    if (!_pendingSingerSongs.TryGetValue(existingSinger.Name, out var list))
                    {
                        list = [];
                        _pendingSingerSongs[existingSinger.Name] = list;
                    }

                    bool alreadyHasSong = RotationHelpers.IsSameSong(existingSinger.SongTitle, existingSinger.Artist, title, artist)
                        || list.Any(p => RotationHelpers.IsSameSong(p.Title, p.Artist, title, artist));
                    if (!alreadyHasSong)
                    {
                        list.Add(new PendingSong
                        {
                            Title = title,
                            Artist = artist,
                            Key = key,
                            Tempo = tempo,
                            Notes = notes,
                            Source = source,
                            ExternalLink = externalLink,
                            IsMusic = isMusic
                        });
                    }

                    if (SelectedSinger != null && RotationHelpers.IsSameSingerName(SelectedSinger.Name, existingSinger.Name))
                    {
                        RefreshSelectedSingerQueue();
                    }
                }
            }

            ResolveEstimatedPerformanceSeconds();
            RecalculateAllWaitsAndEstimations();
            _display.UpdateRotation([.. Rotation]);
            RotationStateChanged?.Invoke();
            return;
        }

        // Second, check if singer is in the inactive list and reinstate them:
        var inactiveSinger = InactiveSingers.FirstOrDefault(s => !s.IsMusic && RotationHelpers.IsSameSingerName(s.Name, name));
        if (inactiveSinger != null)
        {
            inactiveSinger.IsInactive = false;
            inactiveSinger.SongTitle = title;
            inactiveSinger.Artist = artist;
            inactiveSinger.Key = key;
            inactiveSinger.Tempo = tempo;
            inactiveSinger.Notes = notes;
            inactiveSinger.Source = source;
            inactiveSinger.ExternalLink = externalLink;
            inactiveSinger.DuetPartnerName = duetPartner;
            inactiveSinger.Score = score;
            inactiveSinger.AverageRating = avgRating;
            inactiveSinger.RatingCount = ratingCount;
            inactiveSinger.TotalSongsSung = totalSongsSung;
            inactiveSinger.IsMusic = isMusic;
            inactiveSinger.IsSpecial = isSpecial;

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
            return;
        }

        Lyracist.Services.Database.SingerHistoryService.RestoreSinger(name);

        // Save to database as a persistent Singer if qualifying
        if (NameFormatting.IsQualifyingDatabaseSingerName(name))
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    using var context = new Lyracist.Data.LyracistDbContext();
                    var dbSinger = context.Singers.FirstOrDefault(s => s.Name == name);
                    if (dbSinger == null)
                    {
                        dbSinger = new Lyracist.Data.Models.Singer { Name = name, JoinDate = System.DateTime.UtcNow };
                        context.Singers.Add(dbSinger);
                        context.SaveChanges();
                        Lyracist.Data.LyracistDbContext.EnsureAndSyncDedicatedSingersDatabase(mainDbIsAuthoritativeForProfiles: true);

                        // Reload names
                        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
                        {
                            LoadSingerNames();
                        });
                    }
                }
                catch (Exception ex)
                {
                    AppLogger.LogError(ex, "AddSinger: failed to persist new singer to database");
                }
            });
        }

        var newSinger = new Singer
        {
            Name = name,
            SongTitle = title,
            Artist = artist,
            Key = key,
            Tempo = tempo,
            Notes = notes,
            Source = source,
            ExternalLink = externalLink,
            DuetPartnerName = duetPartner,
            Score = score,
            AverageRating = avgRating,
            RatingCount = ratingCount,
            TotalSongsSung = totalSongsSung,
            IsMusic = isMusic,
            IsSpecial = isSpecial
        };
        RotationHelpers.InsertNewSinger(Rotation, newSinger);
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();
        ResolveEstimatedPerformanceSeconds();
        RecalculateAllWaitsAndEstimations();

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);

        // Existing and reinstated singers returned above, so reaching here means a name that is new to
        // tonight's rotation (the service also skips anyone it already welcomed earlier tonight).
        if (!isMusic && !isSpecial)
        {
            WelcomeScreenService.Instance.Enabled = AppSettings.WelcomeScreenEnabled;
            WelcomeScreenService.Instance.Seconds = AppSettings.WelcomeScreenSeconds;
            WelcomeScreenService.Instance.TargetMonitorDevice = AppSettings.WelcomeScreenMonitor;
            WelcomeScreenService.Instance.SelectedDesign = AppSettings.WelcomeScreenDesign;
            WelcomeScreenService.Instance.TryWelcome(name);
        }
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
        if (SelectedSinger != null)
        {
            var removed = SelectedSinger;
            string name = removed.Name;
            string title = removed.SongTitle;
            string artist = removed.Artist;

            bool wasCurrent = removed.IsCurrent;
            Singer? nextCurrent = null;

            if (wasCurrent)
            {
                // Honors a manual Next override and never picks (and thereby un-pauses) a paused singer.
                nextCurrent = Lyracist.Shared.RotationHelpers.FindNextEligibleSinger(Rotation, removed, isLastRound: IsLastRound);
            }

            if (removed.IsRotationStart)
            {
                Lyracist.Shared.RotationHelpers.HandleSingerRetiredOrRemoved(Rotation, removed);
            }

            // Promote before removing: Rotation.Remove below fires CollectionChanged synchronously,
            // which KaraokeViewModel resyncs off of. If nobody were IsCurrent yet at that instant, its
            // resync would race our own promotion and pick a different singer (first-in-list-order)
            // before this method's own UpdateNextSingerHighlight call ran, leaving two singers
            // simultaneously flagged current.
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

            // If this performer is currently singing, stop playback
            if (string.Equals(name, _mediaEngine.ActiveSingerName, StringComparison.OrdinalIgnoreCase))
            {
                await _mediaEngine.Stop();
            }

            // Log performance history in database
            SavePerformanceHistory(name, title, artist, removed.Key, removed.Tempo, removed.Source, removed.ExternalLink);
            RecordPerformedSong(name, title, artist, removed.Key, removed.DuetPartnerName, removed.Tempo);

            // Check if there is a pending song for this singer!
            if (_pendingSingerSongs.TryGetValue(name, out var list) && list.Count > 0)
            {
                var nextSong = list[0];
                list.RemoveAt(0);

                // Add the singer back to the end of the rotation with the next song
                Rotation.Add(new Singer
                {
                    Name = name,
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

            if (SelectedSinger != null && SelectedSinger.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                RefreshSelectedSingerQueue();
            }

            RecalculateAllWaitsAndEstimations();
            RotationStateChanged?.Invoke();
            _display.UpdateRotation([.. Rotation]);
        }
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
        public string Source { get; init; } = "Local";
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
            var dbSinger = context.Singers.FirstOrDefault(s => s.Name.ToLower() == cleanName.ToLower());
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
        if (InactiveSingers.Contains(singer))
        {
            InactiveSingers.Remove(singer);
        }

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

    [RelayCommand]
    private void DoneSinger(Singer singer)
    {
        if (singer == null) return;

        int previousIdx = Math.Max(0, Rotation.IndexOf(singer));

        if (singer.IsMusic)
        {
            _lastFinishedTurn = new FinishedTurnSnapshot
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
                IsMusic = true,
                IsSpecial = singer.IsSpecial,
                HasSungInLastRound = singer.HasSungInLastRound,
                CompletedCount = singer.CompletedCount,
                TotalSongsSung = singer.TotalSongsSung,
                ScaryokeCategory = singer.ScaryokeCategory,
                ScaryokeColor = singer.ScaryokeColor
            };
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
            return;
        }

        string name = singer.Name;
        string title = singer.SongTitle;
        string artist = singer.Artist;
        string priorKey = singer.Key;
        double priorTempo = singer.Tempo;
        string priorNotes = singer.Notes;
        string priorSource = singer.Source;
        string priorExternalLink = singer.ExternalLink;
        string priorDuet = singer.DuetPartnerName;
        bool priorSpecial = singer.IsSpecial;
        bool priorHasSungLastRound = singer.HasSungInLastRound;
        int priorCompletedCount = singer.CompletedCount;
        int priorTotalSongsSung = singer.TotalSongsSung;
        string? priorScaryokeCategory = singer.ScaryokeCategory;
        string? priorScaryokeColor = singer.ScaryokeColor;

        if (IsLastRound)
        {
            singer.HasSungInLastRound = true;
        }

        // 1. Increment completed count (cap at 10) and total songs sung
        singer.CompletedCount = Math.Min(singer.CompletedCount + 1, 10);
        singer.TotalSongsSung++;

        // 2. Log performance history in database and session history
        SavePerformanceHistory(name, title, artist, singer.Key, singer.Tempo, singer.Source, singer.ExternalLink);
        RecordPerformedSong(name, title, artist, singer.Key, singer.DuetPartnerName, singer.Tempo);
        PerformedSong? recordedSession = SessionPerformedSongs.LastOrDefault();

        // Clear duet partner and Scaryoke category challenge for subsequent rounds/songs in rotation
        singer.DuetPartnerName = string.Empty;
        singer.ScaryokeCategory = null;
        singer.ScaryokeColor = null;

        // Advance rotation to next active singer relative to singer
        RunRotationOrderChange(() =>
            Lyracist.Shared.RotationHelpers.AdvanceRotationAfterFinished(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound));

        // If the singer was a one-time special performer, automatically mark them inactive and transfer to InactiveSingers
        if (priorSpecial || singer.IsSpecial)
        {
            _lastFinishedTurn = new FinishedTurnSnapshot
            {
                Singer = singer,
                PreviousIndex = previousIdx,
                SongTitle = title,
                Artist = artist,
                Key = priorKey,
                Tempo = priorTempo,
                Notes = priorNotes,
                Source = priorSource,
                ExternalLink = priorExternalLink,
                DuetPartnerName = priorDuet,
                IsMusic = false,
                IsSpecial = true,
                HasSungInLastRound = priorHasSungLastRound,
                CompletedCount = priorCompletedCount,
                TotalSongsSung = priorTotalSongsSung,
                ScaryokeCategory = priorScaryokeCategory,
                ScaryokeColor = priorScaryokeColor,
                RecordedSessionSong = recordedSession
            };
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
            return;
        }

        // 3. Check for pending songs
        PendingSong? poppedPending = null;
        if (_pendingSingerSongs.TryGetValue(name, out var list) && list.Count > 0)
        {
            var nextSong = list[0];
            poppedPending = nextSong;
            list.RemoveAt(0);

            // Update to next song
            singer.SongTitle = nextSong.Title;
            singer.Artist = nextSong.Artist;
            singer.Key = nextSong.Key;
            singer.Tempo = nextSong.Tempo;
            singer.Notes = nextSong.Notes;
            singer.Source = nextSong.Source;
            singer.ExternalLink = nextSong.ExternalLink;
            singer.IsMusic = nextSong.IsMusic;
        }
        else
        {
            // Clear song
            singer.SongTitle = string.Empty;
            singer.Artist = string.Empty;
            singer.Key = "0";
            singer.Tempo = 1.0;
            singer.ExternalLink = string.Empty;
            singer.Source = "Local";
        }

        _lastFinishedTurn = new FinishedTurnSnapshot
        {
            Singer = singer,
            PreviousIndex = previousIdx,
            SongTitle = title,
            Artist = artist,
            Key = priorKey,
            Tempo = priorTempo,
            Notes = priorNotes,
            Source = priorSource,
            ExternalLink = priorExternalLink,
            DuetPartnerName = priorDuet,
            IsMusic = false,
            IsSpecial = false,
            HasSungInLastRound = priorHasSungLastRound,
            CompletedCount = priorCompletedCount,
            TotalSongsSung = priorTotalSongsSung,
            ScaryokeCategory = priorScaryokeCategory,
            ScaryokeColor = priorScaryokeColor,
            PoppedPendingSong = poppedPending,
            RecordedSessionSong = recordedSession
        };
        OnPropertyChanged(nameof(CanUndoLastFinish));

        if (SelectedSinger != null && SelectedSinger.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        {
            RefreshSelectedSingerQueue();
        }

        // Linked Singers stays linked all night (no auto-unlink) - EnforceLinkedAdjacency exempts a
        // pair while either half IsCurrent, so this won't drag the finished singer back up next to a
        // partner who was just promoted to perform next; once neither is current anymore (both have
        // had their turn), it re-unites them for their next joint turn.
        Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
        RefreshLinkedPartnerNames();

        ResolveEstimatedPerformanceSeconds();
        Lyracist.Shared.RotationHelpers.RecalculateEstimatedWaits(Rotation, isLastRound: IsLastRound, defaultEstimatedPerformanceSeconds: AppSettings.DefaultSongLengthMinutes * 60.0, enabled: AppSettings.ShowEstimatedWaitTime);

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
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
                .ToList()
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

        RunRotationOrderChange(() =>
        {
            if (pausing && singer.IsRotationStart)
            {
                Lyracist.Shared.RotationHelpers.HandleSingerRetiredOrRemoved(Rotation, singer);
            }

            Singer? nextCurrent = wasCurrent ? Lyracist.Shared.RotationHelpers.FindNextEligibleSinger(Rotation, singer, isLastRound: IsLastRound) : null;

            singer.IsPaused = pausing;

            if (wasCurrent)
            {
                singer.IsCurrent = false;

                // Promote before moving: Move fires CollectionChanged, which KaraokeViewModel resyncs off of.
                if (nextCurrent != null)
                {
                    Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, nextCurrent, FloatCurrentSingerToTop, isLastRound: IsLastRound);
                }

                // Send the paused former-current singer to the end of the active rotation.
                if (FloatCurrentSingerToTop)
                {
                    int oldIndex = Rotation.IndexOf(singer);
                    if (oldIndex >= 0 && oldIndex < Rotation.Count - 1)
                    {
                        Rotation.Move(oldIndex, Rotation.Count - 1);
                    }
                }
            }
            else if (!pausing && !singer.IsSkipped && (!IsLastRound || !singer.HasSungInLastRound)
                     && Lyracist.Shared.RotationHelpers.GetCurrentSinger(Rotation) == null)
            {
                Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation, singer, FloatCurrentSingerToTop, isLastRound: IsLastRound);
            }

            Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        });

        RefreshLinkedPartnerNames();

        // If they are currently singing and we paused them, pause the music
        if (singer.IsPaused && string.Equals(singer.Name, _mediaEngine.ActiveSingerName, StringComparison.OrdinalIgnoreCase))
        {
            await _mediaEngine.Pause();
        }

        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
    }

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
            singer.IsInactive = false;
            InactiveSingers.Remove(singer);
            Rotation.Add(singer);
            Lyracist.Shared.RotationHelpers.EnforceLinkedAdjacency(Rotation);
            RefreshLinkedPartnerNames();
            Lyracist.Shared.RotationHelpers.EnsureRotationStartFlag(Rotation);
            Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
        }
        else
        {
            bool wasCurrent = singer.IsCurrent;
            Singer? nextCurrent = null;

            if (wasCurrent)
            {
                // Honors a manual Next override and never picks (and thereby un-pauses) a paused singer.
                nextCurrent = Lyracist.Shared.RotationHelpers.FindNextEligibleSinger(Rotation, singer, isLastRound: IsLastRound);
            }

            if (singer.IsRotationStart)
            {
                Lyracist.Shared.RotationHelpers.HandleSingerRetiredOrRemoved(Rotation, singer);
            }

            singer.IsInactive = true;

            // Promote before removing from Rotation below (which fires CollectionChanged
            // synchronously, resynced by KaraokeViewModel) — see RemoveSinger for why the order matters.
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

            // If they are currently singing and we set them inactive, stop playback
            if (string.Equals(singer.Name, _mediaEngine.ActiveSingerName, StringComparison.OrdinalIgnoreCase))
            {
                await _mediaEngine.Stop();
            }

            if (wasCurrent)
            {
                Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation, isLastRound: IsLastRound);
            }
        }

        RecalculateAllWaitsAndEstimations();
        RotationStateChanged?.Invoke();
        _display.UpdateRotation([.. Rotation]);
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

    private void SavePerformanceHistory(string name, string title, string artist, string key = "0", double tempo = 1.0, string source = "Local", string link = "")
    {
        if (string.IsNullOrEmpty(name)) return;
        string activeVenue = AppSettings.SelectedVenue;

        Lyracist.Services.Database.SingerHistoryService.QueueHistoryWrite(() =>
        {
            try
            {
                // Persist to SingerHistory & Singers with Key, Tempo, and Venue (only for qualifying 1st & last or distinct names)
                Lyracist.Services.Database.SingerHistoryService.RecordCompletedPerformance(
                    name,
                    title,
                    artist,
                    activeVenue,
                    key,
                    tempo,
                    source,
                    link,
                    incrementTotalSongs: true);

                if (!Lyracist.Services.Database.SingerHistoryService.IsEligibleDatabaseSinger(name))
                {
                    return;
                }

                string cleanName = NameFormatting.CleanSingerName(name);
                using var context = new Lyracist.Data.LyracistDbContext();
                var dbSinger = context.Singers.FirstOrDefault(s => s.Name.ToLower() == cleanName.ToLower());
                if (dbSinger != null)
                {
                    // Find corresponding song to get SongId, or create a transient one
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

                    if (dbSong != null)
                    {
                        int parsedKey = 0;
                        if (!string.IsNullOrWhiteSpace(key))
                        {
                            string cleanKey = key.TrimStart('+');
                            int.TryParse(cleanKey, out parsedKey);
                        }

                        var entry = new Lyracist.Data.Models.RotationEntry
                        {
                            SingerId = dbSinger.SingerId,
                            SongId = dbSong.SongId,
                            Status = "Finished",
                            RequestedKey = parsedKey,
                            RequestedTempo = tempo <= 0 ? 1.0 : tempo,
                            TimestampAdded = System.DateTime.UtcNow
                        };
                        context.RotationEntries.Add(entry);
                    }

                    context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                AppLogger.LogError(ex, "SavePerformanceHistory: failed to save performance history to database");
            }
        });
    }
}
