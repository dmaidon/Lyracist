// Edited on Dec 14, 2026 @ 16:22:00 -> Sync dedicated singers database and sort/filter qualifying SingerNames cleanly in KaraokeViewModel
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Lyracist.Core.Helpers;
using Lyracist.Core.Interfaces;
using Lyracist.Services.Display;
using Lyracist.Services.Integration;
using Lyracist.Services.Database;
using Lyracist.Services.Media;
using Lyracist.Models;
using Lyracist.Shared;
using Microsoft.EntityFrameworkCore;
using Wpf.Ui;


namespace Lyracist.ViewModels;

public partial class KaraokeViewModel : BaseViewModel
{
    private readonly IMediaEngine _mediaEngine;
    private readonly IDisplayService _displayService;
    private readonly ILibraryService _libraryService;
    private readonly IShowFlowService _showFlow;
    private readonly IOccasionService _occasions;
    private readonly IRequestService _requests;
    private readonly INavigationService _navigation;
    private readonly ExternalLinkService _externalLinkService;
    private readonly System.Windows.Threading.DispatcherTimer _searchDebounceTimer;
    private int _searchRequestToken;

    // Separate from _searchRequestToken above: local and external search are two independent
    // async operations fired from the same debounce tick, each needing its own "only the latest
    // request wins" guard - sharing one counter would let one flow's request invalidate the
    // other's in-flight request.
    private int _externalSearchRequestToken;

    public RotationViewModel Rotation { get; }

    private AutoAdvanceManager? _autoAdvance;
    public AutoAdvanceManager? AutoAdvance
    {
        get => _autoAdvance;
        set
        {
            if (_autoAdvance != null)
            {
                _autoAdvance.StateChanged -= HandleAutoAdvanceManagerStateChanged;
                _autoAdvance.CountdownTick -= HandleAutoAdvanceManagerCountdownTick;
            }

            _autoAdvance = value;

            if (_autoAdvance != null)
            {
                _autoAdvance.StateChanged += HandleAutoAdvanceManagerStateChanged;
                _autoAdvance.CountdownTick += HandleAutoAdvanceManagerCountdownTick;
                AutoAdvanceState = _autoAdvance.CurrentState;
            }
        }
    }

    // Mirrors AutoAdvanceManager.CurrentState so the Skip/Start Song buttons can disable
    // themselves while a song start is already committing, instead of silently no-op'ing on a
    // click that arrives during that window (AutoAdvanceManager guards against the race either
    // way — this just gives the DJ visible feedback instead of a dead click).
    private void HandleAutoAdvanceManagerStateChanged(AutoAdvanceState state) => AutoAdvanceState = state;

    // Drives the countdown progress bar (IsAutoAdvanceActive/AutoAdvanceRemainingSeconds, bound in
    // KaraokePage.xaml) from the real, running AutoAdvanceManager grace timer. This replaces a
    // subscription further down this constructor to IShowFlowService.AutoAdvanceCountdownTick,
    // whose only source - ShowFlowService.StartAutoAdvanceCountdown() - is never called by
    // anything: that event can never fire, so the countdown UI never updated even though the real
    // auto-advance countdown (in AutoAdvanceManager) was actually running the whole time.
    private void HandleAutoAdvanceManagerCountdownTick(int secondsRemaining, bool active)
    {
        AutoAdvanceRemainingSeconds = secondsRemaining;
        IsAutoAdvanceActive = active;
        OnPropertyChanged(nameof(AutoAdvanceMaxSeconds));
    }

    [ObservableProperty]
    private bool _isScaryokeMode;

    [ObservableProperty]
    private bool _hasPendingKaraokeRequest;

    [ObservableProperty]
    private bool _hasPendingMusicRequest;

    [ObservableProperty]
    private string _currentSongName = "No Song Loaded";

    [ObservableProperty]
    private bool _isPlaying;

    public bool EnableKillVocal
    {
        get => _mediaEngine.EnableKillVocal;
        set
        {
            if (_mediaEngine.EnableKillVocal != value)
            {
                _mediaEngine.EnableKillVocal = value;
                OnPropertyChanged(nameof(EnableKillVocal));
            }
        }
    }

    // Suppresses the seek-on-change side effect in OnSeekPositionChanged while SeekPosition is
    // being updated FROM playback (OnMediaPositionChanged) rather than by the user dragging the
    // slider - otherwise every periodic position refresh would issue a redundant seek.
    private bool _suppressSeekPositionCallback;

    // True while the user has the seek slider's thumb pressed (see KaraokePage's
    // Thumb.DragStarted/DragCompleted handlers). Playback-driven position updates are skipped
    // during a drag so they can't fight the user's own drag and make the slider jump around
    // under their cursor.
    private bool _isDraggingSeekSlider;

    [ObservableProperty]
    private double _seekPosition;

    [ObservableProperty]
    private double _duration;

    public string SeekPositionText => FormatSeekTime(SeekPosition);
    public string DurationText => FormatSeekTime(Duration);
    public bool HasSeekableDuration => Duration > 0;
    public double DurationSliderMaximum => Duration > 0 ? Duration : 1.0;

    private static string FormatSeekTime(double seconds) =>
        TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(seconds >= 3600 ? @"h\:mm\:ss" : @"m\:ss");

    partial void OnSeekPositionChanged(double value)
    {
        OnPropertyChanged(nameof(SeekPositionText));
        if (_suppressSeekPositionCallback) return;
        _mediaEngine.Seek(value);
    }

    partial void OnDurationChanged(double value)
    {
        OnPropertyChanged(nameof(DurationText));
        OnPropertyChanged(nameof(HasSeekableDuration));
        OnPropertyChanged(nameof(DurationSliderMaximum));
    }

    /// <summary>Called from KaraokePage's Thumb.DragStarted handler on the seek slider.</summary>
    public void BeginSeekDrag() => _isDraggingSeekSlider = true;

    /// <summary>Called from KaraokePage's Thumb.DragCompleted handler on the seek slider.</summary>
    public void EndSeekDrag()
    {
        _isDraggingSeekSlider = false;
        _mediaEngine.Seek(SeekPosition);
    }

    private void OnMediaPositionChanged()
    {
        if (_isDraggingSeekSlider) return;

        _suppressSeekPositionCallback = true;
        SeekPosition = _mediaEngine.Position;
        Duration = _mediaEngine.Duration;
        _suppressSeekPositionCallback = false;
    }

    private void OnSongEnded()
    {
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
        {
            IsPlaying = false;
            _currentPlayingMusicSinger = null;
            _suppressSeekPositionCallback = true;
            SeekPosition = 0;
            Duration = 0;
            _suppressSeekPositionCallback = false;

            _displayService.SetLyricsFallbackText("Lyracist — Ready");

            // Return host view to Karaoke screen
            _navigation.Navigate(typeof(Views.Pages.KaraokePage));

            UpdateNowNext();
            var current = Rotation.GetCurrentSinger();
            if (current != null && (!string.IsNullOrWhiteSpace(current.SongTitle) || !string.IsNullOrWhiteSpace(current.ExternalLink)))
            {
                CurrentSongName = !string.IsNullOrWhiteSpace(current.Artist)
                    ? $"{current.Artist} - {current.SongTitle}"
                    : (current.SongTitle ?? "Ready");
            }
            else
            {
                CurrentSongName = "No Song Loaded";
            }
        }));
    }

    [ObservableProperty]
    private string _selectedSongPath = string.Empty;

    [ObservableProperty]
    private ImageSource? _currentFrame;

    public ObservableCollection<SingerHistoryEntry> SingerHistoryResults { get; } = [];

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private ObservableCollection<KaraokeSong> _filteredSongs = [];

    [ObservableProperty]
    private ObservableCollection<KaraokeSong> _filteredMusic = [];

    [ObservableProperty]
    private bool _isPreviewExpanded;

    // Added properties for Singer Assignment & Rotation binding
    [ObservableProperty]
    private KaraokeSong? _selectedSong;

    [ObservableProperty]
    private SingerHistoryEntry? _selectedHistoryEntry;

    // Theme selection properties for header
    public List<string> ThemeModes { get; } = ["Light", "Dark", "System"];

    [ObservableProperty]
    private string _themeMode = AppSettings.ThemeMode;

    partial void OnThemeModeChanged(string value)
    {
        AppSettings.ThemeMode = value;
    }

    public List<int> MusicDelayOptions { get; } = [0, 1, 2, 3, 4, 5, 10, 15, 20, 30];

    public bool AutoPlayRotationMusic
    {
        get => AppSettings.AutoPlayRotationMusic;
        set
        {
            if (AppSettings.AutoPlayRotationMusic != value)
            {
                AppSettings.AutoPlayRotationMusic = value;
                OnPropertyChanged(nameof(AutoPlayRotationMusic));
            }
        }
    }

    public int RotationMusicDelaySeconds
    {
        get => AppSettings.RotationMusicDelaySeconds;
        set
        {
            if (AppSettings.RotationMusicDelaySeconds != value)
            {
                AppSettings.RotationMusicDelaySeconds = value;
                OnPropertyChanged(nameof(RotationMusicDelaySeconds));
            }
        }
    }

    partial void OnSelectedSongChanged(KaraokeSong? value)
    {
        _selectionPending = value != null;
        if (value != null)
        {
            SelectedExternalTrack = null;
            SelectedHistoryEntry = null;
            if (!value.IsKaraoke && !string.IsNullOrEmpty(value.AudioPath))
            {
                SelectedSongPath = value.AudioPath;
                CurrentSongName = !string.IsNullOrWhiteSpace(value.Artist)
                    ? $"{value.Artist} - {value.Title}"
                    : value.Title;
            }
        }
    }

    partial void OnSelectedHistoryEntryChanged(SingerHistoryEntry? value)
    {
        if (value != null)
        {
            SelectedSong = null;
            SelectedExternalTrack = null;
        }
    }

    public ObservableCollection<string> SingerNames { get; } = [];

    public void LoadSingerNames()
    {
        try
        {
            Lyracist.Data.LyracistDbContext.EnsureAndSyncDedicatedSingersDatabase();
            using var context = new Lyracist.Data.LyracistDbContext();
            var list = context.Singers
                .Select(s => new { s.Name, s.IsDistinctName })
                .ToList()
                .Where(s => Lyracist.Shared.NameFormatting.IsQualifyingDatabaseSingerName(s.Name, s.IsDistinctName))
                .Select(s => Lyracist.Shared.NameFormatting.CleanSingerName(s.Name))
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

    [ObservableProperty]
    private string _newSingerName = string.Empty;

    partial void OnNewSingerNameChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            NewSingerNotes = string.Empty;
            SingerHistoryResults.Clear();
            return;
        }

        // Query the new SingerHistory table entries
        System.Threading.Tasks.Task.Run(() =>
        {
            var historyList = Lyracist.Services.Database.SingerHistoryService.GetHistory(value);
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                SingerHistoryResults.Clear();
                foreach (var entry in historyList)
                {
                    SingerHistoryResults.Add(entry);
                }
            });
        });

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
    private int _autoAdvanceRemainingSeconds;

    [ObservableProperty]
    private bool _isAutoAdvanceActive;

    public int AutoAdvanceMaxSeconds => Lyracist.Core.Helpers.AppSettings.AutoAdvanceCountdownSeconds;

    // Added properties for Now/Next prominent display banners
    [ObservableProperty]
    private string _nowSingingName = "None";

    [ObservableProperty]
    private string _nowSingingSong = "No Song";

    [ObservableProperty]
    private string _nextUpName = "None";

    [ObservableProperty]
    private string _nextUpSong = "No Song";

    [ObservableProperty]
    private System.Windows.Media.Imaging.BitmapImage? _qrCodeImage;

    [ObservableProperty]
    private string _joinUrl = string.Empty;

    [ObservableProperty]
    private System.Windows.Media.Imaging.BitmapImage? _kioskQrCodeImage;

    [ObservableProperty]
    private string _kioskUrl = string.Empty;

    [RelayCommand]
    private void OpenKioskQrWindow()
    {
        var window = new Lyracist.Windows.KioskQrCodePopoutWindow();
        window.Owner = System.Windows.Application.Current.MainWindow;
        window.ShowDialog();
    }

    public void RefreshQrCode()
    {
        try
        {
            string ip = AppSettings.GetActiveIPAddress();
            JoinUrl = $"http://{ip}:{AppSettings.TabletPort}";
            KioskUrl = $"http://{ip}:{AppSettings.TabletPort}/kiosk.html";

            using var qrGenerator = new QRCoder.QRCodeGenerator();
            
            using var qrCodeData = qrGenerator.CreateQrCode(JoinUrl, QRCoder.QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new QRCoder.PngByteQRCode(qrCodeData);
            byte[] qrCodeAsPngByteArr = qrCode.GetGraphic(20);
            QrCodeImage = LoadImage(qrCodeAsPngByteArr);

            using var kioskQrCodeData = qrGenerator.CreateQrCode(KioskUrl, QRCoder.QRCodeGenerator.ECCLevel.Q);
            using var kioskQrCode = new QRCoder.PngByteQRCode(kioskQrCodeData);
            byte[] kioskQrCodeAsPngByteArr = kioskQrCode.GetGraphic(20);
            KioskQrCodeImage = LoadImage(kioskQrCodeAsPngByteArr);
        }
        catch (System.Exception ex)
        {
            Lyracist.Shared.Globals.LogError("Lyracist", "Failed to generate QR Code", ex);
        }
    }

    private static System.Windows.Media.Imaging.BitmapImage? LoadImage(byte[] imageData)
    {
        if (imageData == null || imageData.Length == 0) return null;
        var image = new System.Windows.Media.Imaging.BitmapImage();
        using (var mem = new System.IO.MemoryStream(imageData))
        {
            mem.Position = 0;
            image.BeginInit();
            image.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat;
            image.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            image.UriSource = null;
            image.StreamSource = mem;
            image.EndInit();
        }
        image.Freeze();
        return image;
    }

    public double Treble
    {
        get => _mediaEngine.Treble;
        set
        {
            if (Math.Abs(_mediaEngine.Treble - value) > 0.01)
            {
                _mediaEngine.Treble = value;
                OnPropertyChanged(nameof(Treble));
            }
        }
    }

    public double Mid
    {
        get => _mediaEngine.Mid;
        set
        {
            if (Math.Abs(_mediaEngine.Mid - value) > 0.01)
            {
                _mediaEngine.Mid = value;
                OnPropertyChanged(nameof(Mid));
            }
        }
    }

    public double Bass
    {
        get => _mediaEngine.Bass;
        set
        {
            if (Math.Abs(_mediaEngine.Bass - value) > 0.01)
            {
                _mediaEngine.Bass = value;
                OnPropertyChanged(nameof(Bass));
            }
        }
    }

    public double Compressor
    {
        get => _mediaEngine.Compressor;
        set
        {
            if (Math.Abs(_mediaEngine.Compressor - value) > 0.01)
            {
                _mediaEngine.Compressor = value;
                OnPropertyChanged(nameof(Compressor));
            }
        }
    }

    public double Limiter
    {
        get => _mediaEngine.Limiter;
        set
        {
            if (Math.Abs(_mediaEngine.Limiter - value) > 0.01)
            {
                _mediaEngine.Limiter = value;
                OnPropertyChanged(nameof(Limiter));
            }
        }
    }

    [ObservableProperty]
    private string _rotationBannerText = "Welcome to Karaoke Night!";

    [ObservableProperty]
    private bool _showRotationBanner;

    partial void OnRotationBannerTextChanged(string value)
    {
        _displayService.SetRotationAnnouncement(value, ShowRotationBanner);
    }

    partial void OnShowRotationBannerChanged(bool value)
    {
        _displayService.SetRotationAnnouncement(RotationBannerText, value);
    }

    public double Volume
    {
        get => _mediaEngine.Volume;
        set
        {
            if (Math.Abs(_mediaEngine.Volume - value) > 0.01)
            {
                _mediaEngine.Volume = value;
                OnPropertyChanged(nameof(Volume));
            }
        }
    }

    public double Speed
    {
        get => _mediaEngine.Speed;
        set
        {
            if (Math.Abs(_mediaEngine.Speed - value) > 0.01)
            {
                _mediaEngine.Speed = value;
                OnPropertyChanged(nameof(Speed));
            }
        }
    }

    public int Pitch
    {
        get => _mediaEngine.Pitch;
        set
        {
            if (_mediaEngine.Pitch != value)
            {
                _mediaEngine.Pitch = value;
                OnPropertyChanged(nameof(Pitch));
            }
        }
    }

    public string VenueTitleText => $"Venue: {(string.IsNullOrWhiteSpace(AppSettings.SelectedVenue) ? "None" : AppSettings.SelectedVenue)}";
    public string DjTitleText => $"DJ: {(string.IsNullOrWhiteSpace(AppSettings.DjName) ? "Guest DJ" : AppSettings.DjName)}";

    public KaraokeViewModel(
        IMediaEngine mediaEngine,
        IDisplayService displayService,
        ILibraryService libraryService,
        IShowFlowService showFlow,
        IOccasionService occasions,
        RotationViewModel rotationViewModel,
        IRequestService requests,
        INavigationService navigation)
    {
        _mediaEngine = mediaEngine;
        _displayService = displayService;
        _libraryService = libraryService;
        _showFlow = showFlow;
        _occasions = occasions;
        Rotation = rotationViewModel;
        _requests = requests;
        _navigation = navigation;
        _externalLinkService = new ExternalLinkService();

        AppSettings.VenueOrDjChanged += () =>
        {
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                OnPropertyChanged(nameof(VenueTitleText));
                OnPropertyChanged(nameof(DjTitleText));
            });
        };

        // None of the event/timer subscriptions below are ever unsubscribed: KaraokeViewModel
        // is registered AddSingleton in App.xaml.cs, so exactly one instance exists for the
        // app's lifetime and these are meant to live as long as the process does.
        RefreshPendingRequestIndicators();
        _requests.RequestsChanged += (_, _) =>
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(RefreshPendingRequestIndicators);

        // Debounce search-as-you-type so we don't fire a DB query per keystroke;
        // RefreshFilteredList also discards stale results via _searchRequestToken
        // in case an older query's results resolve after a newer one's.
        _searchDebounceTimer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _searchDebounceTimer.Tick += (_, _) =>
        {
            _searchDebounceTimer.Stop();
            RefreshFilteredList();
            if (SelectedSearchTabIndex == 2)
            {
                SearchExternalCommand.Execute(null);
            }
        };

        _mediaEngine.FrameReady += OnFrameReady;
        _mediaEngine.PositionChanged += OnMediaPositionChanged;
        _mediaEngine.SongEnded += OnSongEnded;
        _mediaEngine.Started += OnMediaStarted;
        _mediaEngine.Stopped += OnMediaStopped;
        _libraryService.LibraryUpdated += OnLibraryUpdated;
        LoadSingerNames();
        RefreshQrCode();

        RebuildOccasionMenu();
        _occasions.OccasionsChanged += (_, _) =>
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(RebuildOccasionMenu);

        // Hook rotation updates to sync Now/Next banners
        Rotation.Rotation.CollectionChanged += (s, e) => UpdateNowNext();
        Rotation.RotationStateChanged += UpdateNowNext;

        // The countdown progress bar is driven by AutoAdvance.CountdownTick (wired in the
        // AutoAdvance property setter above) rather than _showFlow.AutoAdvanceCountdownTick here -
        // see the comment on HandleAutoAdvanceManagerCountdownTick for why.

        AppSettings.ThemeModeChanged += theme =>
        {
            if (_themeMode != theme)
            {
                _themeMode = theme;
                OnPropertyChanged(nameof(ThemeMode));
            }
        };

        AppSettings.ShaderSettingsChanged += () =>
        {
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
            {
                OnPropertyChanged(nameof(LyricsShaderPreset));
                OnPropertyChanged(nameof(RotationShaderPreset));
                OnPropertyChanged(nameof(ShaderPresets));
            });
        };

        // Apply starting defaults
        _mediaEngine.Volume = 100.0;
        _mediaEngine.Speed = 1.0;
        _mediaEngine.Pitch = 0;

        // Fetch available monitors for display targeting, prefixing with 'None'
        AvailableScreens.Add(new ScreenInfo { Index = -1, DeviceName = "None (Do not show)" });
        foreach (var screen in _displayService.GetScreens())
        {
            AvailableScreens.Add(screen);
        }

        var prefs = _displayService.GetPreferences();
        var currentLyricsScreen = prefs.LyricsScreenIndex.HasValue
            ? AvailableScreens.FirstOrDefault(s => s.Index == prefs.LyricsScreenIndex.Value)
            : AvailableScreens.FirstOrDefault(s => s.Index == -1);
        _selectedLyricsScreenIndex = currentLyricsScreen != null ? AvailableScreens.IndexOf(currentLyricsScreen) : 0;

        var currentRotationScreen = prefs.RotationScreenIndex.HasValue
            ? AvailableScreens.FirstOrDefault(s => s.Index == prefs.RotationScreenIndex.Value)
            : AvailableScreens.FirstOrDefault(s => s.Index == -1);
        _selectedRotationScreenIndex = currentRotationScreen != null ? AvailableScreens.IndexOf(currentRotationScreen) : 0;

        var currentDjBannerScreen = prefs.DjBannerScreenIndex.HasValue
            ? AvailableScreens.FirstOrDefault(s => s.Index == prefs.DjBannerScreenIndex.Value)
            : AvailableScreens.FirstOrDefault(s => s.Index == -1);
        _selectedDjBannerScreenIndex = currentDjBannerScreen != null ? AvailableScreens.IndexOf(currentDjBannerScreen) : 0;

        _displayService.ScreenAssignmentsChanged += OnScreenAssignmentsChanged;

        RefreshDjBanners();
        InitializeSpecialEvents();

        RefreshFilteredList();
        UpdateNowNext();
    }

    private void OnFrameReady(ImageSource frame)
    {
        CurrentFrame = frame;
    }

    private void OnMediaStarted()
    {
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
        {
            IsPlaying = true;
            if (!string.IsNullOrEmpty(_mediaEngine.ActiveSongTitle))
            {
                CurrentSongName = !string.IsNullOrWhiteSpace(_mediaEngine.ActiveSongArtist)
                    ? $"{_mediaEngine.ActiveSongArtist} - {_mediaEngine.ActiveSongTitle}"
                    : _mediaEngine.ActiveSongTitle;
            }
            if (!string.IsNullOrEmpty(_mediaEngine.CurrentSongPath))
            {
                SelectedSongPath = _mediaEngine.CurrentSongPath;
            }
            NotifyAudioPropertiesChanged();
        }));
    }

    private void OnMediaStopped()
    {
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
        {
            IsPlaying = false;
            _currentPlayingMusicSinger = null;
        }));
    }

    private void OnLibraryUpdated(object? sender, EventArgs e)
    {
        RefreshSubfolderCrates();
        RefreshFilteredList();
    }

    public ObservableCollection<string> SubfolderCrates { get; } = ["All Crates"];

    [ObservableProperty]
    private string _selectedSubfolderCrate = "All Crates";

    partial void OnSelectedSubfolderCrateChanged(string value)
    {
        RefreshFilteredList();
    }

    public void RefreshSubfolderCrates()
    {
        Task.Run(() =>
        {
            var crates = _libraryService.GetSubfolderCrates().ToList();
            System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() =>
            {
                Lyracist.Data.Services.CrateList.Sync(SubfolderCrates, crates);
                if (!SubfolderCrates.Contains(SelectedSubfolderCrate))
                {
                    SelectedSubfolderCrate = Lyracist.Data.Services.CrateList.AllCrates;
                }
            }));
        });
    }

    public void OnNavigatedTo()
    {
        // Refresh credentials and availability from settings
        IsSpotifyAvailable = !string.IsNullOrWhiteSpace(AppSettings.SpotifyClientId);
        IsAmazonAvailable = !string.IsNullOrWhiteSpace(AppSettings.AmazonAccessKey);

        LoadSingerNames();
        if (SubfolderCrates.Count <= 1)
        {
            RefreshSubfolderCrates();
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        OnPropertyChanged(nameof(HasSearchQuery));
        _searchDebounceTimer.Stop();
        _searchDebounceTimer.Start();
    }

    [RelayCommand]
    private void ClearSearchQuery()
    {
        SearchQuery = string.Empty;
    }

    public bool HasSearchQuery => !string.IsNullOrEmpty(SearchQuery);

    private async void RefreshFilteredList()
    {
        string query = SearchQuery;
        string? crate = string.Equals(SelectedSubfolderCrate, "All Crates", StringComparison.OrdinalIgnoreCase)
            ? null
            : SelectedSubfolderCrate;
        int myToken = ++_searchRequestToken;

        try
        {
            // SQLite's "async" API runs synchronously on the calling thread, so push both queries to the
            // pool and run them concurrently; each opens its own DbContext.
            var karaokeTask = Task.Run(async () => (await _libraryService.SearchAsync(query, isMusic: false, subfolderCrate: crate)).ToList());
            var musicTask = Task.Run(async () => (await _libraryService.SearchAsync(query, isMusic: true, subfolderCrate: crate)).ToList());
            await Task.WhenAll(karaokeTask, musicTask);

            // Discard results if a newer search has since been issued.
            if (myToken != _searchRequestToken) return;

            FilteredSongs = new ObservableCollection<KaraokeSong>(karaokeTask.Result);
            FilteredMusic = new ObservableCollection<KaraokeSong>(musicTask.Result);
        }
        catch (Exception ex)
        {
            Lyracist.Shared.Globals.LogError("Lyracist", "Refreshing filtered song list failed", ex);
        }
    }

    private void RefreshPendingRequestIndicators()
    {
        var pending = _requests.GetPending();
        HasPendingKaraokeRequest = pending.Any(r => r.RequestType == "Karaoke");
        HasPendingMusicRequest = pending.Any(r => r.RequestType == "Music");
    }

    [RelayCommand]
    private void NavigateToRequests()
    {
        _navigation.Navigate(typeof(Views.Pages.RequestsPage));
    }

    private void UpdateNowNext()
    {
        string oldSinger = NowSingingName;

        var rotationList = Rotation.Rotation.ToList();
        var activeSingers = rotationList.Where(s => !s.IsPaused && !s.IsInactive && !s.IsSkipped && (!Rotation.IsLastRound || !s.HasSungInLastRound)).ToList();

        if (activeSingers.Count == 0)
        {
            foreach (var s in rotationList)
            {
                s.IsCurrent = false;
                s.IsNext = false;
            }
            NowSingingName = "None";
            NowSingingSong = "No Song";
            NextUpName = "None";
            NextUpSong = "No Song";

            // Song metadata is refreshed unconditionally: the performance recorder names takes from it,
            // and it can change without the singer changing (a singer's next queued song).
            _mediaEngine.ActiveSongTitle = null;
            _mediaEngine.ActiveSongArtist = null;
            _mediaEngine.IsMusicTrack = false;

            if (NowSingingName != oldSinger)
            {
                _mediaEngine.ActiveSingerName = NowSingingName;
                _mediaEngine.ActiveDuetPartnerName = "None";
                NotifyAudioPropertiesChanged();
            }
            return;
        }

        // Find the designated current singer
        Singer? current = rotationList.FirstOrDefault(s => s.IsCurrent);

        // Fallback if current is not set or is no longer active
        bool needsPromotion = current == null || current.IsPaused || current.IsInactive || current.IsSkipped || !rotationList.Contains(current)
            || (Rotation.IsLastRound && current.HasSungInLastRound);
        if (needsPromotion)
        {
            current = activeSingers.FirstOrDefault();
        }

        if (current != null)
        {
            if (needsPromotion)
            {
                // No valid current singer was designated (e.g. first singer of the night, or the
                // previous current singer became paused/inactive/skipped) — promote one and establish next.
                Lyracist.Shared.RotationHelpers.SetCurrentSinger(Rotation.Rotation, current, isLastRound: Rotation.IsLastRound);
            }
            else
            {
                // Current is already correctly designated by whichever command changed it
                // (RotationViewModel.SetCurrentSinger / DoneSinger). Only recompute "next" if the
                // existing designation is missing or stale — never clobber a deliberate "next"
                // that was just set (e.g. a displaced current singer resuming their spot in line).
                Singer? existingNext = Rotation.Rotation.FirstOrDefault(s => s.IsNext);
                bool nextIsValid = existingNext != null && existingNext != current && !existingNext.IsPaused && !existingNext.IsInactive && !existingNext.IsSkipped
                    && (!Rotation.IsLastRound || !existingNext.HasSungInLastRound);
                if (!nextIsValid)
                {
                    Lyracist.Shared.RotationHelpers.UpdateNextSingerHighlight(Rotation.Rotation, isLastRound: Rotation.IsLastRound);
                }
            }

            NowSingingName = current.Name;
            NowSingingSong = string.IsNullOrEmpty(current.SongTitle) ? "No Song" : $"{current.Artist} - {current.SongTitle}";

            Singer? next = Rotation.Rotation.FirstOrDefault(s => s.IsNext);
            if (next != null)
            {
                NextUpName = next.Name;
                NextUpSong = string.IsNullOrEmpty(next.SongTitle) ? "No Song" : $"{next.Artist} - {next.SongTitle}";
            }
            else
            {
                NextUpName = "None";
                NextUpSong = "No Song";
            }
        }
        else
        {
            foreach (var s in rotationList)
            {
                s.IsCurrent = false;
                s.IsNext = false;
            }
            NowSingingName = "None";
            NowSingingSong = "No Song";
            NextUpName = "None";
            NextUpSong = "No Song";
        }

        string partnerName = current?.DuetPartnerName ?? string.Empty;

        // Always keep the song metadata current (see note above) - it must not depend on the singer changing.
        _mediaEngine.ActiveSongTitle = current?.SongTitle;
        _mediaEngine.ActiveSongArtist = current?.Artist;
        _mediaEngine.IsMusicTrack = current?.IsMusic ?? false;

        if (NowSingingName != oldSinger || _mediaEngine.ActiveDuetPartnerName != partnerName)
        {
            _mediaEngine.ActiveSingerName = NowSingingName;
            _mediaEngine.ActiveDuetPartnerName = partnerName;
            NotifyAudioPropertiesChanged();
        }

        CheckAutoPlayMusicTrack(current);
    }

    private System.Threading.CancellationTokenSource? _musicAutoPlayCts;
    private bool _isPlayingPerformerRequest;
    private bool _selectionPending;
    private readonly System.Threading.SemaphoreSlim _playSongGate = new(1, 1);
    private Singer? _currentPlayingMusicSinger;

    private void CheckAutoPlayMusicTrack(Singer? current)
    {
        _musicAutoPlayCts?.Cancel();
        _musicAutoPlayCts = null;

        if (_isPlayingPerformerRequest)
        {
            return;
        }

        if (current == null || !current.IsMusic || !AutoPlayRotationMusic)
        {
            return;
        }

        // Only auto-play if this music track is not already the loaded/playing track
        // to prevent infinite load loops when properties update.
        if (IsPlaying && (_currentPlayingMusicSinger == current || (!string.IsNullOrEmpty(current.ExternalLink) && string.Equals(SelectedSongPath, current.ExternalLink, StringComparison.OrdinalIgnoreCase))))
        {
            return;
        }

        _musicAutoPlayCts = new System.Threading.CancellationTokenSource();
        var token = _musicAutoPlayCts.Token;
        int delaySeconds = RotationMusicDelaySeconds;

        Task.Run(async () =>
        {
            try
            {
                if (delaySeconds > 0)
                {
                    await Task.Delay(delaySeconds * 1000, token);
                }

                if (token.IsCancellationRequested) return;

                await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    if (token.IsCancellationRequested || _isPlayingPerformerRequest) return;
                    var activeCurrent = Rotation.Rotation.FirstOrDefault(s => s.IsCurrent);
                    if (activeCurrent != null && activeCurrent.IsMusic && (activeCurrent == current || (activeCurrent.Name == current.Name && activeCurrent.SongTitle == current.SongTitle)))
                    {
                        await PlayPerformerRequest(activeCurrent);
                    }
                });
            }
            catch (TaskCanceledException) { }
            catch (Exception ex)
            {
                AppLogger.LogError(ex, "CheckAutoPlayMusicTrack: failed to auto-play rotation music");
            }
        }, token);
    }

    private void NotifyAudioPropertiesChanged()
    {
        OnPropertyChanged(nameof(Volume));
        OnPropertyChanged(nameof(Speed));
        OnPropertyChanged(nameof(Pitch));
        OnPropertyChanged(nameof(Treble));
        OnPropertyChanged(nameof(Mid));
        OnPropertyChanged(nameof(Bass));
        OnPropertyChanged(nameof(Compressor));
        OnPropertyChanged(nameof(Limiter));
    }

    [RelayCommand]
    private async Task Play()
    {
        // A paused track whose library selection was already consumed resumes instead of restarting.
        if (!_selectionPending && !_mediaEngine.IsPlaying && !string.IsNullOrEmpty(_mediaEngine.CurrentSongPath) && _mediaEngine.Position > 0)
        {
            _showFlow.OnKaraokeTrackStarted();
            await _mediaEngine.Play();
            IsPlaying = true;
            return;
        }

        // 1. Selected song from library has direct user priority
        if (SelectedSong != null && !string.IsNullOrEmpty(SelectedSong.AudioPath))
        {
            await PlaySong(SelectedSong);
            return;
        }

        // 2. Selected performer in rotation
        if (Rotation.SelectedSinger != null && (!string.IsNullOrWhiteSpace(Rotation.SelectedSinger.SongTitle) || !string.IsNullOrWhiteSpace(Rotation.SelectedSinger.ExternalLink)))
        {
            await PlayPerformerRequest(Rotation.SelectedSinger);
            return;
        }

        // 3. If already loaded and paused mid-track, resume playback
        if (!string.IsNullOrEmpty(_mediaEngine.CurrentSongPath) && _mediaEngine.Position > 0)
        {
            _showFlow.OnKaraokeTrackStarted();
            await _mediaEngine.Play();
            IsPlaying = true;
            return;
        }

        // 4. If currently playing and nothing new is selected, nothing to do
        if (IsPlaying && _mediaEngine.IsPlaying)
        {
            return;
        }

        // 5. Current performer in active rotation
        var currentSinger = Rotation.GetCurrentSinger();
        if (currentSinger != null && (!string.IsNullOrWhiteSpace(currentSinger.SongTitle) || !string.IsNullOrWhiteSpace(currentSinger.ExternalLink)))
        {
            await PlayPerformerRequest(currentSinger);
            return;
        }

        // 6. First active performer in rotation with a song or link ready to play
        var firstActive = Rotation.Rotation.FirstOrDefault(s => !s.IsInactive && !s.IsPaused && (!string.IsNullOrWhiteSpace(s.SongTitle) || !string.IsNullOrWhiteSpace(s.ExternalLink)));
        if (firstActive != null)
        {
            await PlayPerformerRequest(firstActive);
            return;
        }

        string resolvedSelected = SongPathResolver.ResolveSongPath(SelectedSongPath);
        if (!string.IsNullOrEmpty(resolvedSelected) && System.IO.File.Exists(resolvedSelected))
        {
            SelectedSongPath = resolvedSelected;
            _showFlow.OnKaraokeTrackStarted();
            if (_mediaEngine.CurrentSongPath != resolvedSelected)
            {
                await _mediaEngine.LoadSong(resolvedSelected);
            }

            string label = !string.IsNullOrWhiteSpace(CurrentSongName) && CurrentSongName != "No Song Loaded"
                ? CurrentSongName
                : System.IO.Path.GetFileNameWithoutExtension(SelectedSongPath);
            _displayService.SetLyricsFallbackText(label);
            _displayService.ShowLyricsWindow();
            await _mediaEngine.Play();
            IsPlaying = true;
            NotifyAudioPropertiesChanged();
            return;
        }

        // Fallback: If nothing is queued or selected, resume background music
        _showFlow.ResumeBackgroundMusic();
    }

    [RelayCommand]
    private async Task Pause()
    {
        if (!string.IsNullOrEmpty(SelectedSongPath) || _mediaEngine.IsPlaying)
        {
            await _mediaEngine.Pause();
            IsPlaying = false;
        }
        else
        {
            _showFlow.PauseBackgroundMusic();
        }
    }

    [RelayCommand]
    private async Task Stop()
    {
        if (!string.IsNullOrEmpty(SelectedSongPath) || !string.IsNullOrEmpty(_mediaEngine.CurrentSongPath))
        {
            await _mediaEngine.Stop();
            IsPlaying = false;

            _displayService.SetLyricsFallbackText("Lyracist — Ready");

            // Reset the display only - do not route through the normal SeekPosition setter, which
            // would issue a live Seek(0) call against a backend that Stop() just tore down.
            _suppressSeekPositionCallback = true;
            SeekPosition = 0;
            Duration = 0;
            _suppressSeekPositionCallback = false;
        }
        else
        {
            _showFlow.StopOpeningMusic();
            _showFlow.StopFillIn();
            _showFlow.StopEndRotationMusic();
            _showFlow.StopOccasion();
        }
    }

    [RelayCommand]
    private async Task LoadSong()
    {
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Audio & Video files (*.mp3;*.wav;*.cdg;*.mp4)|*.mp3;*.wav;*.cdg;*.mp4|All files (*.*)|*.*"
        };

        if (openFileDialog.ShowDialog() == true)
        {
            SelectedSongPath = openFileDialog.FileName;
            CurrentSongName = System.IO.Path.GetFileName(openFileDialog.FileName);

            IsExternalPerformanceActive = false;
            ExternalPerformanceSource = string.Empty;
            ExternalPerformanceUrl = string.Empty;

            await _mediaEngine.LoadSong(SelectedSongPath);

            // Sync slider states to the view
            OnPropertyChanged(nameof(Volume));
            OnPropertyChanged(nameof(Speed));
            OnPropertyChanged(nameof(Pitch));
            OnPropertyChanged(nameof(Treble));
            OnPropertyChanged(nameof(Mid));
            OnPropertyChanged(nameof(Bass));
            OnPropertyChanged(nameof(Compressor));
            OnPropertyChanged(nameof(Limiter));
        }
    }

    [RelayCommand]
    public void SearchDatabase()
    {
        _searchDebounceTimer.Stop();
        RefreshFilteredList();
        if (SelectedSearchTabIndex == 2)
        {
            SearchExternalCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void ScanFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Select Music Library Folder"
        };

        if (dialog.ShowDialog() == true)
        {
            var folderPath = dialog.FolderName;
            _libraryService.ScanDirectory(folderPath);
        }
    }

    [RelayCommand]
    private async Task PlaySong(KaraokeSong song)
    {
        if (song == null) return;

        string resolvedPath = SongPathResolver.ResolveSongPath(song.AudioPath);
        if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
        {
            IsPlaying = false;
            System.Windows.MessageBox.Show(
                $"Could not locate audio file at '{song.AudioPath}'. Please verify the drive is connected.",
                "File Not Found",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
            return;
        }

        song.AudioPath = resolvedPath;
        SelectedSongPath = resolvedPath;
        CurrentSongName = !string.IsNullOrWhiteSpace(song.Artist)
            ? $"{song.Artist} - {song.Title}"
            : song.Title;

        IsExternalPerformanceActive = false;
        ExternalPerformanceSource = string.Empty;
        ExternalPerformanceUrl = string.Empty;

        _mediaEngine.ActiveSongTitle = song.Title;
        _mediaEngine.ActiveSongArtist = song.Artist;
        _mediaEngine.IsMusicTrack = !song.IsKaraoke;
        _mediaEngine.IsAdHocTrack = true;
        _mediaEngine.ActiveSingerName = null;
        _mediaEngine.ActiveDuetPartnerName = null;
        _mediaEngine.ActivePerformerKey = null;
        _mediaEngine.ActivePerformerTempo = 0;
        _selectionPending = false;

        _showFlow.OnKaraokeTrackStarted();

        // Serialize load+play: a double-click (row double-click plus the row's Play button) otherwise
        // interleaves two LoadSong/Play calls, and the second Play() sees _isPlaying already true and
        // returns early after the first call's media was swapped out -> loaded but silent.
        await _playSongGate.WaitAsync();
        try
        {
            await _mediaEngine.LoadSong(resolvedPath);
            _displayService.SetLyricsFallbackText(CurrentSongName);
            _displayService.ShowLyricsWindow();
            await _mediaEngine.Play();
            IsPlaying = true;
        }
        finally
        {
            _playSongGate.Release();
        }

        // Sync states to the view
        NotifyAudioPropertiesChanged();
    }

    [RelayCommand]
    private void AddSongToRotation(KaraokeSong song)
    {
        if (song == null) return;

        string targetSingerName = NewSingerName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(targetSingerName))
        {
            if (Rotation.SelectedSinger != null)
            {
                targetSingerName = Rotation.SelectedSinger.Name;
            }
            else
            {
                targetSingerName = song.IsKaraoke ? "Singer" : "Music Request";
            }
        }

        Rotation.AddSinger(targetSingerName, song.Title, song.Artist, NewSingerKey, NewSingerNotes, "Local", song.AudioPath, NewDuetPartnerName, isMusic: !song.IsKaraoke);

        // Reset inputs
        NewSingerName = string.Empty;
        NewDuetPartnerName = string.Empty;
        NewSingerNotes = string.Empty;
        NewSingerKey = "0";
        LoadSingerNames();
    }

    [RelayCommand]
    private void AddExternalSongToRotation(ExternalTrack track)
    {
        if (track == null) return;

        string targetSingerName = NewSingerName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(targetSingerName))
        {
            if (Rotation.SelectedSinger != null)
            {
                targetSingerName = Rotation.SelectedSinger.Name;
            }
            else
            {
                targetSingerName = "Singer";
            }
        }

        Rotation.AddSinger(targetSingerName, track.Title, track.Artist, NewSingerKey, NewSingerNotes, track.Source, track.Url, NewDuetPartnerName);

        // Reset inputs
        NewSingerName = string.Empty;
        NewDuetPartnerName = string.Empty;
        NewSingerNotes = string.Empty;
        NewSingerKey = "0";
        LoadSingerNames();
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartSongNowCommand))]
    [NotifyCanExecuteChangedFor(nameof(SkipSingerCommand))]
    private AutoAdvanceState _autoAdvanceState = AutoAdvanceState.Idle;

    // While a song start is already committing, Start/Skip have nothing safe to do until it
    // settles — StartingSong is transient (typically well under a second, while the track loads).
    private bool CanStartOrSkip() => AutoAdvanceState != AutoAdvanceState.StartingSong;

    [RelayCommand(CanExecute = nameof(CanStartOrSkip))]
    public async Task StartSongNow()
    {
        if (AutoAdvance != null)
        {
            await AutoAdvance.StartSongNow();
        }
        else
        {
            await Play();
        }
    }

    [RelayCommand(CanExecute = nameof(CanStartOrSkip))]
    public void SkipSinger()
    {
        if (AutoAdvance != null)
        {
            AutoAdvance.SkipSinger();
        }
        else
        {
            Rotation.SkipCurrentSinger();
        }
    }

    [RelayCommand]
    private void CancelAutoAdvance()
    {
        if (AutoAdvance != null)
        {
            AutoAdvance.CancelGracePeriod();
        }
        else
        {
            _showFlow.CancelAutoAdvance();
        }
    }

    [RelayCommand]
    private void TriggerAutoAdvanceNow()
    {
        if (AutoAdvance != null)
        {
            AutoAdvance.AutoAdvanceToNextSinger();
        }
        else
        {
            _showFlow.TriggerAutoAdvanceNow();
        }
    }

    [RelayCommand]
    private async Task FalseStart()
    {
        // 1. If a song is currently playing or paused mid-song, restart from 0:00 without advancing rotation
        // (a finished or stopped track can still report its old position, so it must not count)
        if (_mediaEngine.HasActiveTrack && (_mediaEngine.IsPlaying || _mediaEngine.Position > 0.5))
        {
            _suppressSeekPositionCallback = true;
            SeekPosition = 0;
            _suppressSeekPositionCallback = false;
            _mediaEngine.Seek(0);
            if (!_mediaEngine.IsPlaying)
            {
                _showFlow.OnKaraokeTrackStarted();
                await _mediaEngine.Play();
                IsPlaying = true;
            }
            return;
        }

        // 2. Otherwise, if a turn was just marked finished by mistake (or ended early), undo the last finish
        if (Rotation.CanUndoLastFinish)
        {
            Rotation.UndoLastFinish();
            UpdateNowNext();
        }
    }

    [RelayCommand]
    private void AddHistorySongToRotation(SingerHistoryEntry entry)
    {
        if (entry == null) return;

        string targetSingerName = NewSingerName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(targetSingerName))
        {
            if (!string.IsNullOrWhiteSpace(entry.SingerName))
            {
                targetSingerName = entry.SingerName;
            }
            else if (Rotation.SelectedSinger != null)
            {
                targetSingerName = Rotation.SelectedSinger.Name;
            }
            else
            {
                targetSingerName = "Singer";
            }
        }

        Rotation.AddSinger(targetSingerName, entry.SongTitle, entry.Artist, entry.Key ?? "0", string.Empty, entry.Source, entry.Link, NewDuetPartnerName, tempo: entry.Tempo > 0.1 ? entry.Tempo : 1.0);
    }

    [RelayCommand]
    private void AddToRotation()
    {
        string targetSingerName = NameFormatting.ProperCase(NewSingerName?.Trim() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(targetSingerName))
        {
            if (SelectedHistoryEntry != null && !string.IsNullOrWhiteSpace(SelectedHistoryEntry.SingerName))
            {
                targetSingerName = SelectedHistoryEntry.SingerName;
            }
            else if (Rotation.SelectedSinger != null)
            {
                targetSingerName = Rotation.SelectedSinger.Name;
            }
            else if (SelectedSong != null && !SelectedSong.IsKaraoke)
            {
                targetSingerName = "Music Request";
            }
            else
            {
                return;
            }
        }

        else if (!string.IsNullOrWhiteSpace(NewSingerSongTitle))
        {
            Rotation.AddSinger(targetSingerName, NewSingerSongTitle, NewSingerArtist, NewSingerKey, NewSingerNotes, "Local", string.Empty, NewDuetPartnerName);
        }
        else if (SelectedSong != null)
        {
            Rotation.AddSinger(targetSingerName, SelectedSong.Title, SelectedSong.Artist, NewSingerKey, NewSingerNotes, "Local", SelectedSong.AudioPath, NewDuetPartnerName, isMusic: !SelectedSong.IsKaraoke);
        }
        else if (SelectedExternalTrack != null)
        {
            Rotation.AddSinger(targetSingerName, SelectedExternalTrack.Title, SelectedExternalTrack.Artist, NewSingerKey,
                NewSingerNotes, SelectedExternalTrack.Source, SelectedExternalTrack.Url, NewDuetPartnerName);
        }
        else if (SelectedHistoryEntry != null)
        {
            Rotation.AddSinger(targetSingerName, SelectedHistoryEntry.SongTitle, SelectedHistoryEntry.Artist, NewSingerKey,
                NewSingerNotes, SelectedHistoryEntry.Source, SelectedHistoryEntry.Link, NewDuetPartnerName);
        }
        else if (!string.IsNullOrWhiteSpace(CustomExternalUrl))
        {
            var parsed = _externalLinkService.ParseUrl(CustomExternalUrl);
            if (parsed != null)
            {
                string title = NameFormatting.ProperCase(string.IsNullOrWhiteSpace(CustomExternalTitle) ? parsed.Title : CustomExternalTitle);
                string artist = NameFormatting.ProperCase(string.IsNullOrWhiteSpace(CustomExternalArtist) ? parsed.Artist : CustomExternalArtist);
                Rotation.AddSinger(targetSingerName, title, artist, NewSingerKey, NewSingerNotes, parsed.Source, CustomExternalUrl, NewDuetPartnerName);
            }
        }
        else
        {
            Rotation.AddSinger(targetSingerName, string.Empty, string.Empty, NewSingerKey, NewSingerNotes, "Local", string.Empty, NewDuetPartnerName);
        }

        // Reset inputs
        NewSingerName = string.Empty;
        NewSingerSongTitle = string.Empty;
        NewSingerArtist = string.Empty;
        NewDuetPartnerName = string.Empty;
        NewSingerNotes = string.Empty;
        NewSingerKey = "0";
        CustomExternalUrl = string.Empty;
        CustomExternalTitle = string.Empty;
        CustomExternalArtist = string.Empty;
        SelectedHistoryEntry = null;

        LoadSingerNames();
    }

    [RelayCommand]
    private void ResetAudio()
    {
        Volume = 100.0;
        Speed = 1.0;
        Pitch = 0;
        Treble = 0.0;
        Mid = 0.0;
        Bass = 0.0;
        Compressor = 0.0;
        Limiter = 0.0;
    }

    [RelayCommand]
    private void SaveSingerAudioDefaults()
    {
        string singerName = _mediaEngine.ActiveSingerName ?? string.Empty;
        if (string.IsNullOrWhiteSpace(singerName) || singerName.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            if (Rotation.SelectedSinger != null)
                singerName = Rotation.SelectedSinger.Name;
        }

        if (string.IsNullOrWhiteSpace(singerName) || singerName.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            System.Windows.MessageBox.Show(
                "Please select an active singer or performer in the rotation first.",
                "No Singer Selected",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
            return;
        }

        // 1. Save Mic Level (Gain), 3-band EQ, Dynamics, and base Key/Tempo to SingerAudioSettings
        var settings = new Lyracist.Data.Models.SingerAudioSettings
        {
            Gain = Volume,
            Treble = Treble,
            Mid = Mid,
            Bass = Bass,
            Compressor = Compressor,
            Limiter = Limiter,
            Key = Pitch,
            Tempo = Speed
        };
        _libraryService.SaveSingerSettings(singerName, settings);

        // 2. If a current or selected performer has a song, save Pitch & Speed into SingerHistory and Rotation
        var activeSinger = Rotation.Rotation.FirstOrDefault(s => s.Name.Equals(singerName, StringComparison.OrdinalIgnoreCase))
                           ?? Rotation.SelectedSinger;
        if (activeSinger != null)
        {
            activeSinger.Key = Pitch.ToString("+0;-0;0");
            activeSinger.Tempo = Speed;

            if (!string.IsNullOrWhiteSpace(activeSinger.SongTitle))
            {
                Lyracist.Services.Database.SingerHistoryService.SaveHistory(
                    singerName,
                    activeSinger.SongTitle,
                    activeSinger.Artist,
                    activeSinger.Source,
                    activeSinger.ExternalLink,
                    activeSinger.Key,
                    activeSinger.Tempo,
                    AppSettings.SelectedVenue,
                    incrementTimesPerformed: false);
            }
        }

        System.Windows.MessageBox.Show(
            $"Saved vocal EQ, mic level ({Volume:0}%), key ({Pitch:+0;-0;0}), and tempo ({Speed:0.0}x) for {singerName}.",
            "Singer Audio Saved",
            System.Windows.MessageBoxButton.OK,
            System.Windows.MessageBoxImage.Information);
    }

    [RelayCommand]
    private void RecallSingerAudioDefaults()
    {
        string singerName = _mediaEngine.ActiveSingerName ?? string.Empty;
        if (string.IsNullOrWhiteSpace(singerName) || singerName.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            if (Rotation.SelectedSinger != null)
                singerName = Rotation.SelectedSinger.Name;
        }

        if (string.IsNullOrWhiteSpace(singerName) || singerName.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            System.Windows.MessageBox.Show(
                "Please select an active singer or performer in the rotation first.",
                "No Singer Selected",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
            return;
        }

        var activeSinger = Rotation.Rotation.FirstOrDefault(s => s.Name.Equals(singerName, StringComparison.OrdinalIgnoreCase))
                           ?? Rotation.SelectedSinger;

        if (activeSinger != null && !string.IsNullOrWhiteSpace(activeSinger.SongTitle))
        {
            var recalled = Lyracist.Services.Database.SingerHistoryService.GetSongHistory(singerName, activeSinger.SongTitle, activeSinger.Artist);
            if (recalled.HasValue)
            {
                activeSinger.Key = recalled.Value.Key;
                activeSinger.Tempo = recalled.Value.Tempo;
                _mediaEngine.ActivePerformerKey = activeSinger.Key;
                _mediaEngine.ActivePerformerTempo = activeSinger.Tempo;
            }
            else
            {
                var dbSettings = _libraryService.GetSingerSettings(singerName);
                if (dbSettings.SingerId > 0)
                {
                    activeSinger.Key = dbSettings.Key.ToString("+0;-0;0");
                    activeSinger.Tempo = dbSettings.Tempo > 0.1 ? dbSettings.Tempo : 1.0;
                    _mediaEngine.ActivePerformerKey = activeSinger.Key;
                    _mediaEngine.ActivePerformerTempo = activeSinger.Tempo;
                }
            }
        }

        _mediaEngine.UpdateAudioParameters();
        NotifyAudioPropertiesChanged();
    }

    [RelayCommand]
    private void ShowRotation()
    {
        _displayService.ShowRotationWindow();
    }

    [RelayCommand]
    private void ShowLyrics()
    {
        _displayService.ShowLyricsWindow();
    }

    [RelayCommand]
    private void OpenScaryokeWheel()
    {
        var wheel = App.AppHost.Services.GetRequiredService<Windows.ScaryokeWindow>();
        wheel.RebuildWheel();
        _displayService.ShowRotationWindow();
        wheel.Show();
        wheel.Activate();
    }

    [RelayCommand]
    private void OpenKaraokeStudio()
    {
        var studio = new Windows.KaraokeStudioWindow
        {
            Owner = System.Windows.Application.Current?.MainWindow
        };
        studio.ShowDialog();
        _libraryService.NotifyLibraryUpdated();
    }

    [RelayCommand]
    private void TogglePreviewExpand()
    {
        IsPreviewExpanded = !IsPreviewExpanded;
    }

    [RelayCommand]
    private void PitchUp()
    {
        Pitch = Math.Min(Pitch + 1, 6);
    }

    [RelayCommand]
    private void PitchDown()
    {
        Pitch = Math.Max(Pitch - 1, -6);
    }

    [RelayCommand]
    private void EditSongSettings(KaraokeSong song)
    {
        if (song == null) return;
        var window = App.AppHost.Services.GetRequiredService<Windows.SongSettingsWindow>();
        window.ViewModel.Load(song);
        window.Owner = System.Windows.Application.Current.MainWindow;
        if (window.ShowDialog() == true)
        {
            _mediaEngine.UpdateAudioParameters();
            NotifyAudioPropertiesChanged();
        }
    }

    [RelayCommand]
    private void EditSingerSettings(Singer singer)
    {
        if (singer == null) return;
        var window = App.AppHost.Services.GetRequiredService<Windows.SingerSettingsWindow>();
        window.ViewModel.Load(singer);
        window.Owner = System.Windows.Application.Current.MainWindow;
        if (window.ShowDialog() == true)
        {
            _mediaEngine.UpdateAudioParameters();
            NotifyAudioPropertiesChanged();
        }
    }

    [RelayCommand]
    private async Task PlayPerformerRequest(Singer singer)
    {
        if (singer == null || _isPlayingPerformerRequest) return;
        _isPlayingPerformerRequest = true;

        try
        {
            // Mark this singer as current in the static list
            foreach (var s in Rotation.Rotation)
            {
                s.IsCurrent = ReferenceEquals(s, singer);
            }
            UpdateNowNext();

            // Check if it's an external link
            if (singer.Source == "Spotify" || singer.Source == "YouTube" || singer.Source == "Amazon")
            {
                IsPlaying = false;
                _currentPlayingMusicSinger = null;
                CurrentSongName = $"{singer.Artist} - {singer.SongTitle} [{singer.Source}]";
                _mediaEngine.ActiveSingerName = singer.Name;
                _mediaEngine.ActiveDuetPartnerName = singer.DuetPartnerName;
                await _mediaEngine.Stop();

                // Stop background music as performance is launching externally
                _showFlow.OnKaraokeTrackStarted();

                IsExternalPerformanceActive = true;
                ExternalPerformanceSource = singer.Source;
                ExternalPerformanceUrl = singer.ExternalLink;

                try
                {
                    if (!string.IsNullOrWhiteSpace(singer.ExternalLink))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(singer.ExternalLink) { UseShellExecute = true });
                    }
                }
                catch (Exception ex)
                {
                    System.Windows.MessageBox.Show($"Failed to open external link: {ex.Message}", "Playback Error", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                }
                return;
            }

            string localPath = string.Empty;
            string resolvedLink = SongPathResolver.ResolveSongPath(singer.ExternalLink);
            if (!string.IsNullOrWhiteSpace(resolvedLink) && System.IO.File.Exists(resolvedLink))
            {
                localPath = resolvedLink;
                singer.ExternalLink = resolvedLink;
            }
            else
            {
                var localMatch = _libraryService.Search($"{singer.SongTitle} {singer.Artist}", singer.IsMusic).FirstOrDefault();
                if (localMatch == null && !string.IsNullOrWhiteSpace(singer.SongTitle))
                {
                    localMatch = _libraryService.Search(singer.SongTitle, singer.IsMusic).FirstOrDefault();
                }

                // If not found in the primary category (e.g. music vs karaoke), search the other library
                if (localMatch == null)
                {
                    localMatch = _libraryService.Search($"{singer.SongTitle} {singer.Artist}", !singer.IsMusic).FirstOrDefault();
                    if (localMatch == null && !string.IsNullOrWhiteSpace(singer.SongTitle))
                    {
                        localMatch = _libraryService.Search(singer.SongTitle, !singer.IsMusic).FirstOrDefault();
                    }
                }

                if (localMatch != null)
                {
                    localPath = SongPathResolver.ResolveSongPath(localMatch.AudioPath);
                    if (string.IsNullOrEmpty(singer.ExternalLink) || !System.IO.File.Exists(singer.ExternalLink))
                    {
                        singer.ExternalLink = localPath;
                    }
                }
            }

            if (!string.IsNullOrEmpty(localPath) && System.IO.File.Exists(localPath))
            {
                IsPlaying = false;
                CurrentSongName = $"{singer.Artist} - {singer.SongTitle}";
                _mediaEngine.ActiveSingerName = singer.Name;
                _mediaEngine.ActiveDuetPartnerName = singer.DuetPartnerName;
                _mediaEngine.ActivePerformerKey = singer.Key;
                _mediaEngine.ActivePerformerTempo = singer.Tempo;
                _mediaEngine.ActiveSongTitle = singer.SongTitle;
                _mediaEngine.ActiveSongArtist = singer.Artist;
                _mediaEngine.IsMusicTrack = singer.IsMusic;
                _mediaEngine.IsAdHocTrack = false;
                _selectionPending = false;

                IsExternalPerformanceActive = false;
                ExternalPerformanceSource = string.Empty;
                ExternalPerformanceUrl = string.Empty;

                SelectedSongPath = localPath;
                if (singer.IsMusic)
                {
                    _currentPlayingMusicSinger = singer;
                }
                else
                {
                    _currentPlayingMusicSinger = null;
                }

                _showFlow.OnKaraokeTrackStarted();

                await _mediaEngine.LoadSong(localPath);

                string songLabel = !string.IsNullOrWhiteSpace(singer.Artist)
                    ? $"{singer.Artist} - {singer.SongTitle}"
                    : singer.SongTitle;
                _displayService.SetLyricsFallbackText(songLabel);
                _displayService.ShowLyricsWindow();

                await _mediaEngine.Play();
                IsPlaying = true;
                NotifyAudioPropertiesChanged();
            }
            else
            {
                IsPlaying = false;
                System.Windows.MessageBox.Show(
                    $"Could not locate file matching '{singer.SongTitle}' by '{singer.Artist}'. Please verify the drive is connected.",
                    "Song Not Found",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
            }
        }
        finally
        {
            _isPlayingPerformerRequest = false;
        }
    }

    [RelayCommand]
    private async Task LoadAndPlaySelectedPerformer()
    {
        Singer? targetSinger = Rotation.SelectedSinger;

        if (targetSinger == null && !string.IsNullOrEmpty(NowSingingName) && !NowSingingName.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            targetSinger = Rotation.Rotation.FirstOrDefault(s => s.Name.Equals(NowSingingName, StringComparison.OrdinalIgnoreCase));
        }

        if (targetSinger == null)
        {
            targetSinger = Rotation.Rotation.FirstOrDefault(s => !s.IsInactive && !s.IsPaused && (!string.IsNullOrWhiteSpace(s.SongTitle) || !string.IsNullOrWhiteSpace(s.ExternalLink)));
        }

        if (targetSinger == null) return;

        _displayService.ShowRotationWindow();
        _displayService.HighlightSinger(targetSinger);

        await PlayPerformerRequest(targetSinger);
    }

    [RelayCommand]
    private void OpenAdjustSynthDisplay()
    {
        var window = new Windows.AdjustSynthDisplayWindow();
        window.Owner = System.Windows.Application.Current.MainWindow;
        window.ShowDialog();
    }
}
