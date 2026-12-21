// Edited on Dec 20, 2026 @ 12:30:00 -> Add TeamSelectionVM navigation to MainViewModel
using System.Collections.ObjectModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FamilyFeud.Models;
using FamilyFeud.Services;
using Lyracist.Shared;

namespace FamilyFeud.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly IFamilyFeudDatabaseService _db;
    private readonly Action<string> _notify;

    public ObservableCollection<FeudGameRecord> Records { get; } = [];

    public HistoryViewModel(IFamilyFeudDatabaseService db, Action<string> notify)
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
    private void DeleteRecord(FeudGameRecord? record)
    {
        if (record == null) return;
        _db.DeleteGameRecord(record.Id);
        Refresh();
        _notify("Deleted game record.");
    }
}

public partial class SettingsViewModel : ObservableObject
{
    private readonly IFamilyFeudDatabaseService _db;
    private readonly FeudSettings _settings;
    private readonly Action<FeudSettings> _onApplied;
    private readonly Action<string> _notify;

    [ObservableProperty] private string _hostName;
    [ObservableProperty] private string _venueName;
    [ObservableProperty] private bool _allowAdultCategory;
    [ObservableProperty] private bool _enableSoundEffects;
    [ObservableProperty] private double _soundVolume;
    [ObservableProperty] private bool _autoOpenAudienceDisplay;

    public string DatabasePath => _db.DatabasePath;

    public SettingsViewModel(
        IFamilyFeudDatabaseService db,
        FeudSettings settings,
        Action<FeudSettings> onApplied,
        Action<string> notify)
    {
        _db = db;
        _settings = settings;
        _onApplied = onApplied;
        _notify = notify;

        _hostName = settings.HostName;
        _venueName = settings.VenueName;
        _allowAdultCategory = settings.AllowAdultCategory;
        _enableSoundEffects = settings.EnableSoundEffects;
        _soundVolume = settings.SoundVolume;
        _autoOpenAudienceDisplay = settings.AutoOpenAudienceDisplay;
    }

    [RelayCommand]
    private void SaveSettings()
    {
        _settings.HostName = string.IsNullOrWhiteSpace(HostName) ? "DJ Host" : HostName.Trim();
        _settings.VenueName = string.IsNullOrWhiteSpace(VenueName) ? "Live Game Night" : VenueName.Trim();
        _settings.AllowAdultCategory = AllowAdultCategory;
        _settings.EnableSoundEffects = EnableSoundEffects;
        _settings.SoundVolume = Math.Clamp(SoundVolume, 0.0, 1.0);
        _settings.AutoOpenAudienceDisplay = AutoOpenAudienceDisplay;

        _db.SaveSettings(_settings);
        _onApplied(_settings);
        _notify("Settings saved.");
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
            Title = "1. Quick Start & 300-Point Win Rule",
            AccentColor = "#F59E0B",
            Summary = "Regular game rounds only (no Fast Money) — first family to reach 300 points wins!",
            Content =
                "1. Click '📺 Audience Screen' in the top bar to project the 16:9 game board to your secondary monitor or TV.\n\n" +
                "2. Enter Family 1 and Family 2 names in the '🎮 Game Host' tab, choose a Category (or leave 'All Categories'), and click '🎲 Next Random Survey'.\n\n" +
                "3. Select a 3s, 5s, 10s, or 15s Answer Countdown Timer on your Host Console and click '⏱ Start Timer' anytime you give a player time to answer — a silent visual countdown clock & progress bar appears on the Audience Screen (stopping automatically as soon as you reveal an answer or hit Strike).\n\n" +
                "4. Click any of the 8 answer cards on your Host Console when a player guesses it — the Audience Display flips the answer open, adds the points (default format: 1x in Rounds 1–3, 2x in Round 4, 3x in Round 5; or choose the 4-round format 1x, 1x, 2x, 3x from the Format box) to the Round Bank, and plays yes_ding.mp3!\n\n" +
                "5. Click '❌ Strike' for wrong answers (flashes ❌ / ❌❌ / ❌❌❌ on the Audience Display with buzzer.mp3), then click '💰 Award Bank to Family 1' or '💰 Award Bank to Family 2'.\n\n" +
                "6. 🎯 300 Points Wins (No Fast Money): Play consists solely of regular rounds (plus a single winner-take-all ⚡ Sudden Death question if nobody has 300 after the 3x round). The moment either family reaches 300 or more points, they automatically win the game, trigger the Family Feud theme song & Winner Banner, and save the result to History (you can still click '👁️ Reveal Remaining' to show any unguessed answers on the final board)!"
        });
        HelpTopics.Add(new HelpTopic
        {
            Title = "2. 1,099 Surveys, Sudden Death & Adults Only (18+)",
            AccentColor = "#EC4899",
            Summary = "11 regular categories (1,054 regular surveys), 45 Sudden Death tie-breakers, and Adults Only (18+).",
            Content =
                "• The SQLite database (Data\\familyfeud.db) ships with 1,054 regular multi-answer surveys across 11 categories (Classic TV Show Favorites, Funny & Hilarious, Kids & Family Friendly, Everyday Life & Home, Food/Drink & Dining, Pop Culture/TV/Music, Work/Money & Tech, Travel/Holidays & Outdoors, Sports/Games & Bar Night, Relationships & Dating, and Adults Only 18+ / Cheeky) PLUS 45 dedicated single-answer Sudden Death tie-breaker questions (1,099 total built-in surveys) — auto-seeding any newly added built-in surveys into existing databases on startup.\n\n" +
                "• ⚡ Sudden Death (Tie-Breaker Only): Sudden Death questions have ONLY a single #1 Top Answer (3x Triple points) and are NEVER dealt during normal rounds. Once the 3x round has been awarded and neither family has 300 points, the '⚡ Sudden Death' button unlocks on the Host Console. It is ONE winner-take-all game on a centered single-slot board: whichever family the bank is awarded to wins the game.\n\n" +
                "• Toggle '🔞 Include Adults Only (18+)' on the Host Console or in Settings to include or exclude cheeky adult surveys (both regular and Sudden Death) for family vs. late-night bar crowds.\n\n" +
                "• Open '📋 Survey Bank' to search all surveys, launch any specific survey, or add your own custom regular or single-answer Sudden Death surveys."
        });
        HelpTopics.Add(new HelpTopic
        {
            Title = "3. Silent Answer Timer, Soundboard & Custom Audio",
            AccentColor = "#38BDF8",
            Summary = "3s / 5s / 10s / 15s silent visual countdown clock, live DJ Soundboard, and custom Sounds\\ overrides.",
            Content =
                "• ⏱ Silent Visual Answer Countdown Timer (3s / 5s / 10s / 15s): Choose 3s, 5s, 10s, or 15s under Round Controls and click '⏱ Start Timer'. The Audience Screen shows a large numeric countdown and shrinking progress bar WITHOUT distracting per-second beeps, turns crimson at 3 seconds or below, plays buzzer.mp3 at 0s ('TIME'S UP!'), and automatically stops & hides the instant you reveal an answer or click Strike.\n\n" +
                "• 🔊 Show Audio & Smooth Theme Fade-Out: Opening a new game or winning at 300+ points plays family_feud_theme.mp3 (and smoothly fades it out over ~0.95s when you deal the first survey). Revealing an answer plays yes_ding.mp3, and Strikes / Time's Up play buzzer.mp3.\n\n" +
                "• 🎛️ Custom Audio Overrides: Drop your own yes_ding, buzzer (also used for Time's Up unless you add timeup), timeup, faceoff, roundwin, or family_feud_theme (.mp3 or .wav) files into the runtime Sounds\\ folder next to FamilyFeud.exe to customize show audio anytime (synthesized PCM fallbacks are generated automatically if audio files are absent)."
        });
        HelpTopics.Add(new HelpTopic
        {
            Title = "4. Multi-Monitor Projection, Undo & History",
            AccentColor = "#10B981",
            Summary = "Direct borderless Monitor 2 projection, Identify Monitors flash cards, Undo rollback, and Game History.",
            Content =
                "• 📺 Multi-Monitor Audience Screen: Open '📺 Monitors' to select one or more secondary HDMI/TV displays (click '🔦 Identify Monitors' to flash large monitor numbers on every connected screen) or click '📺 Audience Screen' in the top header bar. Borderless Audience Windows position directly onto Monitor 2 without requiring Esc or manual dragging.\n\n" +
                "• ↩ Full Undo Stack: Accidentally revealed the wrong answer, clicked Strike, or awarded the bank to the wrong family? Click '↩ Undo' to roll back scores, strikes, revealed slots, and even an automatic 300-point Game Over history entry.\n\n" +
                "• ⌨️ Host Console Shortcuts: Ctrl+1…8 reveal an answer, Ctrl+X Strike, Ctrl+Z Undo, F2 / F3 award the bank to Family 1 / 2, F4 next random survey, F6 start/stop the answer timer.\n\n• 🗂️ Game History: Every completed 300-point game (or manual '🏁 Finish & Save Game') is saved in Data\\familyfeud.db and browsable under '🗂️ History'."
        });
        SelectedTopic = HelpTopics[0];
    }
}

public partial class AboutViewModel : ObservableObject
{
    public string AppTitle => "Family Feud — Host Edition";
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
        "A standalone WPF + FluentUI live Family Feud game-show hosting console for DJs, KJs, pubs, and live event hosts in the Lyracist / PAROLE Software suite.";
}

public partial class MainViewModel : ObservableObject
{
    private readonly FeudDisplayManager _displayManager;
    private readonly FeudSettings _settings;

    public GameHostViewModel GameHostVM { get; }
    public TeamSelectionViewModel TeamSelectionVM { get; }
    public SurveyBankViewModel SurveyBankVM { get; }
    public DisplayViewModel DisplayVM { get; }
    public HistoryViewModel HistoryVM { get; }
    public SettingsViewModel SettingsVM { get; }
    public HelpViewModel HelpVM { get; }
    public AboutViewModel AboutVM { get; }

    [ObservableProperty] private object _currentView;
    [ObservableProperty] private string _activeTabTitle = "Live Game Host Console";
    [ObservableProperty] private string _statusNotification = "Ready — Select a category and click 'Next Random Survey'!";
    [ObservableProperty] private bool _isAudienceDisplayOpen;

    [ObservableProperty] private bool _isHostTabActive = true;
    [ObservableProperty] private bool _isTeamSelectionTabActive;
    [ObservableProperty] private bool _isSurveyBankTabActive;
    [ObservableProperty] private bool _isDisplayTabActive;
    [ObservableProperty] private bool _isHistoryTabActive;
    [ObservableProperty] private bool _isSettingsTabActive;
    [ObservableProperty] private bool _isHelpTabActive;
    [ObservableProperty] private bool _isAboutTabActive;

    public MainViewModel(
        FeudDisplayManager displayManager,
        FeudSettings settings,
        GameHostViewModel gameHostVM,
        TeamSelectionViewModel teamSelectionVM,
        SurveyBankViewModel surveyBankVM,
        DisplayViewModel displayVM,
        HistoryViewModel historyVM,
        SettingsViewModel settingsVM,
        HelpViewModel helpVM,
        AboutViewModel aboutVM)
    {
        _displayManager = displayManager;
        _settings = settings;
        GameHostVM = gameHostVM;
        TeamSelectionVM = teamSelectionVM;
        SurveyBankVM = surveyBankVM;
        DisplayVM = displayVM;
        HistoryVM = historyVM;
        SettingsVM = settingsVM;
        HelpVM = helpVM;
        AboutVM = aboutVM;

        _currentView = GameHostVM;
        _displayManager.DisplayStateChanged += (_, _) =>
        {
            IsAudienceDisplayOpen = _displayManager.HasActiveDisplays;
        };
    }

    public void Notify(string message) => StatusNotification = $"{DateTime.Now:HH:mm:ss}  •  {message}";

    [RelayCommand]
    private void ToggleAudienceDisplay()
    {
        if (_displayManager.HasActiveDisplays)
        {
            _displayManager.CloseAll();
            Notify("Closed Audience Display.");
        }
        else
        {
            int count = _displayManager.OpenSelectedMonitors(_settings.SelectedMonitorDeviceNames);
            Notify(count > 0 ? $"Audience Display opened on {count} monitor(s)." : "No monitors detected.");
        }
    }

    [RelayCommand] public void NavigateToHost() { ClearTabs(); IsHostTabActive = true; ActiveTabTitle = "Live Game Host Console"; CurrentView = GameHostVM; }
    [RelayCommand] private void NavigateToTeamSelection() { ClearTabs(); IsTeamSelectionTabActive = true; ActiveTabTitle = "Team Selection & Random Draft"; CurrentView = TeamSelectionVM; }
    [RelayCommand] private void NavigateToSurveyBank() { ClearTabs(); IsSurveyBankTabActive = true; SurveyBankVM.ReloadCategories(); SurveyBankVM.Refresh(); ActiveTabTitle = $"Survey Bank ({SurveyBankVM.TotalSurveyCount:N0} Surveys)"; CurrentView = SurveyBankVM; }
    [RelayCommand] private void NavigateToDisplay() { ClearTabs(); IsDisplayTabActive = true; ActiveTabTitle = "Multi-Monitor Projection"; DisplayVM.RefreshMonitors(); CurrentView = DisplayVM; }
    [RelayCommand] private void NavigateToHistory() { ClearTabs(); IsHistoryTabActive = true; ActiveTabTitle = "Played Game History"; HistoryVM.Refresh(); CurrentView = HistoryVM; }
    [RelayCommand] private void NavigateToSettings() { ClearTabs(); IsSettingsTabActive = true; ActiveTabTitle = "Host & Game Settings"; CurrentView = SettingsVM; }
    [RelayCommand] private void NavigateToHelp() { ClearTabs(); IsHelpTabActive = true; ActiveTabTitle = "DJ & Host Guide"; CurrentView = HelpVM; }
    [RelayCommand] private void NavigateToAbout() { ClearTabs(); IsAboutTabActive = true; ActiveTabTitle = "About Family Feud — Host Edition"; CurrentView = AboutVM; }

    private void ClearTabs()
    {
        IsHostTabActive = false;
        IsTeamSelectionTabActive = false;
        IsSurveyBankTabActive = false;
        IsDisplayTabActive = false;
        IsHistoryTabActive = false;
        IsSettingsTabActive = false;
        IsHelpTabActive = false;
        IsAboutTabActive = false;
    }
}
