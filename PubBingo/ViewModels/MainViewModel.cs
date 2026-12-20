// Edited on Dec 20, 2026 @ 11:07:00 -> Add MobilePlayersVM navigation to MainViewModel
using System.Collections.ObjectModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyracist.Shared;
using PubBingo.Models;
using PubBingo.Services;

namespace PubBingo.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly IPubBingoDatabaseService _db;
    private readonly Action<string> _notify;

    public ObservableCollection<BingoGameRecord> Records { get; } = [];

    public HistoryViewModel(IPubBingoDatabaseService db, Action<string> notify)
    {
        _db = db;
        _notify = notify;
        Refresh();
    }

    [RelayCommand]
    public void Refresh()
    {
        Records.Clear();
        foreach (var r in _db.GetGameHistory()) Records.Add(r);
    }

    [RelayCommand]
    private void DeleteRecord(BingoGameRecord? record)
    {
        if (record == null) return;
        _db.DeleteGameRecord(record.Id);
        Refresh();
        _notify("Deleted Bingo game history entry.");
    }
}

public partial class SettingsViewModel : ObservableObject
{
    private readonly IPubBingoDatabaseService _db;
    private readonly BingoSettings _settings;
    private readonly Action<BingoSettings> _onApplied;
    private readonly Action<string> _notify;

    [ObservableProperty] private string _hostName;
    [ObservableProperty] private string _venueName;
    [ObservableProperty] private string _defaultPrizeText;
    [ObservableProperty] private bool _freeSpaceWild;
    [ObservableProperty] private bool _animateBallRoll;
    [ObservableProperty] private bool _enableSoundEffects;
    [ObservableProperty] private double _soundVolume;
    [ObservableProperty] private bool _autoOpenAudienceDisplay;

    public string DatabasePath => _db.DatabasePath;

    public SettingsViewModel(
        IPubBingoDatabaseService db,
        BingoSettings settings,
        Action<BingoSettings> onApplied,
        Action<string> notify)
    {
        _db = db;
        _settings = settings;
        _onApplied = onApplied;
        _notify = notify;

        _hostName = settings.HostName;
        _venueName = settings.VenueName;
        _defaultPrizeText = settings.DefaultPrizeText;
        _freeSpaceWild = settings.FreeSpaceWild;
        _animateBallRoll = settings.AnimateBallRoll;
        _enableSoundEffects = settings.EnableSoundEffects;
        _soundVolume = settings.SoundVolume;
        _autoOpenAudienceDisplay = settings.AutoOpenAudienceDisplay;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _settings.HostName = string.IsNullOrWhiteSpace(HostName) ? "DJ Host" : HostName.Trim();
        _settings.VenueName = string.IsNullOrWhiteSpace(VenueName) ? "Live Pub Bingo Night" : VenueName.Trim();
        _settings.DefaultPrizeText = string.IsNullOrWhiteSpace(DefaultPrizeText) ? "$25 Bar Tab" : DefaultPrizeText.Trim();
        _settings.FreeSpaceWild = FreeSpaceWild;
        _settings.AnimateBallRoll = AnimateBallRoll;
        _settings.EnableSoundEffects = EnableSoundEffects;
        _settings.SoundVolume = Math.Clamp(SoundVolume, 0.0, 1.0);
        _settings.AutoOpenAudienceDisplay = AutoOpenAudienceDisplay;

        _db.SaveSettings(_settings);
        _onApplied(_settings);
        _notify("Pub Bingo settings saved.");
    }
}

public partial class HelpViewModel : ObservableObject
{
    public ObservableCollection<HelpTopic> HelpTopics { get; } = [];
    [ObservableProperty] private HelpTopic? _selectedTopic;

    public HelpViewModel()
    {
        HelpTopics.Add(new HelpTopic
        {
            Title = "1. Classic 1–75 Pub Bingo Quick Start",
            AccentColor = "#10B981",
            Summary = "Host-paced 75-ball Bingo (B 1–15, I 16–30, N 31–45, G 46–60, O 61–75) with 1-click Select Number.",
            Content =
                "1. Click '📺 Audience Screen' in the top bar to project the 16:9 Master 1–75 Flashboard & 5×5 Winning Pattern Indicator onto your venue TV or secondary monitor.\n\n" +
                "2. On the '🎱 Bingo Caller' console, select tonight's Game Pattern (e.g., Standard Bingo, 4-Corners, Z-Diagonal, Letter X, Pub Six-Pack, or Blackout) and type the round's Prize (e.g., '$25 Bar Tab' or 'Free Appetizer').\n\n" +
                "3. Click the big green '🎱 SELECT NUMBER' button (or press Spacebar / F4) whenever you are ready to call the next ball! The game randomly draws one uncalled number from 1–75, tumbles the ball cage (if enabled), lights it up on the B-I-N-G-O Master Board, and displays the giant color-coded ball on the Audience Display.\n\n" +
                "4. Using a physical wire ball cage too? Simply click any individual number tile (1–75) on your Host Master Board to manually call & light up that exact number on the TV!"
        });
        HelpTopics.Add(new HelpTopic
        {
            Title = "2. 16 Built-In Game Patterns + 5×5 Pattern Designer",
            AccentColor = "#F59E0B",
            Summary = "Standard Bingo, 4-Corners, Z-Diagonal, Double Bingo, Letter X/T/L, Postage Stamps, Six-Pack, Picture Frames & Blackout.",
            Content =
                "• Built-In Game Options: Switch patterns anytime from the Host Console dropdown or browse '🎯 Game Patterns' for:\n" +
                "  – Standard Bingo (Any horizontal, vertical, or diagonal 5-in-a-row)\n" +
                "  – 4-Corners (All 4 outside B & O corners)\n" +
                "  – Z-Diagonal (Top row + diagonal + bottom row forming a giant Z)\n" +
                "  – Double Bingo (Any 2 lines), Letter X (Criss-Cross), Letter T, Letter L\n" +
                "  – Plus Sign (+), Diamond, Small Picture Frame (3×3 ring), Outside Picture Frame (16-square border)\n" +
                "  – Pub Six-Pack (2×3 block), Postage Stamp (2×2), Double Postage Stamp, Flying Kite, and Blackout / Coverall (all 25 squares).\n\n" +
                "• Live 5×5 Pattern Card on TV: Every pattern automatically renders a glowing 5×5 B-I-N-G-O visual card on the Audience Screen so patrons across a loud bar always see what shape they are playing for.\n\n" +
                "• Custom Pattern Studio: Open '🎯 Game Patterns' to click squares on the interactive 5×5 designer grid and save your own venue specials (e.g., 'Letter M for Mulligan's' or ' mug shape') into SQLite!"
        });
        HelpTopics.Add(new HelpTopic
        {
            Title = "3. 'BINGO!' Hold, Instant Card Verifier & Winner Banner",
            AccentColor = "#38BDF8",
            Summary = "Pause the room on a BINGO shout, type card numbers to verify instantly, resume on False Alarms, or crown the Winner.",
            Content =
                "• 🚨 Hold for BINGO Claim: When someone shouts 'BINGO!', click '🚨 BINGO! (Hold)' (or press F5). The Audience Screen flashes a gold '🚨 BINGO CLAIMED — VERIFYING CARD!' banner and pauses any active Auto-Caller.\n\n" +
                "• 🔍 Instant Number Verifier: Have the player read off the winning numbers on their paper card and type them into the 'Quick Card Verifier' box (e.g., '4 19 48 72' or 'B4, I19, G48, O72'). Pub Bingo immediately highlights whether ALL numbers were called (✅) or flags any uncalled numbers (❌)!\n\n" +
                "• ❌ False Alarm vs. 🏆 Official Winner: If a number wasn't called, click '❌ False Alarm (Resume)' to sound the buzzer and keep playing! If valid, enter the winner's name and click '🏆 Confirm Winner' to launch the Winner Celebration Banner, play the fanfare, and save the game to '🗂️ History'."
        });
        HelpTopics.Add(new HelpTopic
        {
            Title = "4. Multi-Monitor Projection, Auto-Caller, Undo & Hotkeys",
            AccentColor = "#A855F7",
            Summary = "Multi-monitor TV projection, hands-free Auto-Caller, Undo rollback, custom Sounds\\ audio, and keyboard shortcuts.",
            Content =
                "• 📺 Multi-Monitor Projection: Open '📺 Monitors' to select one or more secondary TV/HDMI monitors (use '🔦 Identify Monitors' to flash large screen numbers) or click '📺 Audience Screen' in the top bar.\n\n" +
                "• ⏱ Optional Hands-Free Auto-Caller: Need to walk the floor handing out cards or drinks? Select 4s–15s and click '▶ Auto-Call' to draw balls automatically on a visible countdown.\n\n" +
                "• ↩ Full Undo Stack & Custom Audio: Click '↩ Undo' (Ctrl+Z) to un-call an accidental click or roll back a winner confirmation. Drop custom .mp3 or .wav files (ball_tick, ball_pop, bingo_claim, false_alarm, bingo_winner, new_game) into the runtime Sounds\\ folder next to PubBingo.exe to customize show audio.\n\n" +
                "• ⌨️ Keyboard Shortcuts: Space / F4 = Select Next Number (when not typing in a text box), F5 = Hold for BINGO Claim, Ctrl+Z = Undo, Ctrl+N = New Game."
        });

        SelectedTopic = HelpTopics[0];
    }
}

public partial class AboutViewModel : ObservableObject
{
    public string AppTitle => "Pub Bingo — Host Edition";
    public string CompanyText => $"{Globals.CompanyName}  •  Created by {Globals.AuthorName}";
    public string VersionText
    {
        get
        {
            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            return $"Version {ver?.Major ?? 1}.{ver?.Minor ?? 0}.{ver?.Build ?? 0}.{ver?.Revision ?? 0}";
        }
    }
    public string CopyrightText => Globals.Copyright;
    public string DescriptionText =>
        "A standalone WPF + Fluent UI + MVVM 75-ball Pub Bingo live hosting console for DJs, KJs, bars, breweries, and event hosts in the Lyracist / PAROLE Software suite.";
}

public partial class MainViewModel : ObservableObject
{
    private readonly BingoDisplayManager _displayManager;
    private readonly BingoSettings _settings;

    public GameHostViewModel GameHostVM { get; }
    public PatternLibraryViewModel PatternLibraryVM { get; }
    public MobilePlayersViewModel MobilePlayersVM { get; }
    public DisplayViewModel DisplayVM { get; }
    public HistoryViewModel HistoryVM { get; }
    public SettingsViewModel SettingsVM { get; }
    public HelpViewModel HelpVM { get; }
    public AboutViewModel AboutVM { get; }

    [ObservableProperty] private object _currentView;
    [ObservableProperty] private string _activeTabTitle = "Live 1–75 Pub Bingo Host Console";
    [ObservableProperty] private string _statusNotification = "Ready — Choose a Game Pattern and click 'SELECT NUMBER' to call the first ball!";
    [ObservableProperty] private bool _isAudienceDisplayOpen;

    public MainViewModel(
        BingoDisplayManager displayManager,
        BingoSettings settings,
        GameHostViewModel gameHostVM,
        PatternLibraryViewModel patternLibraryVM,
        MobilePlayersViewModel mobilePlayersVM,
        DisplayViewModel displayVM,
        HistoryViewModel historyVM,
        SettingsViewModel settingsVM,
        HelpViewModel helpVM,
        AboutViewModel aboutVM)
    {
        _displayManager = displayManager;
        _settings = settings;
        GameHostVM = gameHostVM;
        PatternLibraryVM = patternLibraryVM;
        MobilePlayersVM = mobilePlayersVM;
        DisplayVM = displayVM;
        HistoryVM = historyVM;
        SettingsVM = settingsVM;
        HelpVM = helpVM;
        AboutVM = aboutVM;

        _currentView = GameHostVM;
        _displayManager.DisplayStateChanged += (_, _) => IsAudienceDisplayOpen = _displayManager.HasActiveDisplays;
    }

    public void Notify(string message) => StatusNotification = message;

    [RelayCommand]
    public void NavigateToHost()
    {
        CurrentView = GameHostVM;
        ActiveTabTitle = "Live 1–75 Pub Bingo Host Console";
    }

    [RelayCommand]
    public void NavigateToPatterns()
    {
        PatternLibraryVM.Refresh();
        CurrentView = PatternLibraryVM;
        ActiveTabTitle = "Bingo Game Patterns & 5×5 Custom Designer";
    }

    [RelayCommand]
    public void NavigateToMobilePlayers()
    {
        MobilePlayersVM.RefreshPlayers();
        CurrentView = MobilePlayersVM;
        ActiveTabTitle = "Mobile Players & QR Code Connect";
    }

    [RelayCommand]
    public void NavigateToDisplay()
    {
        DisplayVM.RefreshMonitors();
        CurrentView = DisplayVM;
        ActiveTabTitle = "Multi-Monitor Audience Projection";
    }

    [RelayCommand]
    public void NavigateToHistory()
    {
        HistoryVM.Refresh();
        CurrentView = HistoryVM;
        ActiveTabTitle = "Completed Pub Bingo Game History";
    }

    [RelayCommand]
    public void NavigateToSettings()
    {
        CurrentView = SettingsVM;
        ActiveTabTitle = "Host, Venue & Audio Settings";
    }

    [RelayCommand]
    public void NavigateToHelp()
    {
        CurrentView = HelpVM;
        ActiveTabTitle = "DJ Host Guide & Pattern Rules";
    }

    [RelayCommand]
    public void NavigateToAbout()
    {
        CurrentView = AboutVM;
        ActiveTabTitle = "About Pub Bingo — Host Edition";
    }

    [RelayCommand]
    public void ToggleAudienceDisplay()
    {
        if (_displayManager.HasActiveDisplays)
        {
            _displayManager.CloseAll();
            Notify("Audience Screen closed.");
        }
        else
        {
            int count = _displayManager.OpenSelectedMonitors(_settings.SelectedMonitorDeviceNames);
            Notify(count > 0 ? $"Audience Screen projected to {count} monitor(s)." : "No monitors detected.");
        }
    }
}
