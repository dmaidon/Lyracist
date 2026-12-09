// Edited on Dec 8, 2026 @ 18:00:00 -> Dynamic WelcomeStageSubtitle reflecting 1,099+ live survey bank count
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FamilyFeud.Models;
using FamilyFeud.Services;

namespace FamilyFeud.ViewModels;

public partial class GameHostViewModel : ObservableObject
{
    private readonly FeudGameEngine _engine;
    private readonly IFamilyFeudDatabaseService _db;
    private readonly IFeudSoundService _sound;
    private readonly AudienceDisplayViewModel _audienceVm;
    private readonly Action<string> _notify;
    private readonly Action _onHistoryChanged;
    private readonly HashSet<long> _playedSurveyIds = [];
    private readonly List<(long Id, string Category)> _loadedSurveys = [];
    private FeudSettings _settings;
    private long? _savedHistoryRecordId;

    /// <summary>Optional confirmation prompt (message → proceed?). Null = always proceed.</summary>
    public Func<string, bool>? Confirm { get; set; }

    public IReadOnlyList<FeudFormatOption> GameFormats { get; } =
    [
        new(FeudGameFormat.ThreeOneX, "3-1x, 1-2x, 1-3x (5 rounds)"),
        new(FeudGameFormat.TwoOneX, "2-1x, 1-2x, 1-3x (4 rounds)")
    ];

    public ObservableCollection<string> Categories { get; } = [];
    public ObservableCollection<SurveyAnswer> CurrentAnswers { get; } = [];
    public ObservableCollection<string> EventLog { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AwardTeam1ButtonText))]
    private string _team1Name = "Family 1";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AwardTeam2ButtonText))]
    private string _team2Name = "Family 2";

    public string AwardTeam1ButtonText => $"💰 Award Bank to {(string.IsNullOrWhiteSpace(Team1Name) ? "Family 1" : Team1Name.Trim())}";
    public string AwardTeam2ButtonText => $"💰 Award Bank to {(string.IsNullOrWhiteSpace(Team2Name) ? "Family 2" : Team2Name.Trim())}";
    private int? _surveyCountCache;
    public string WelcomeStageSubtitle =>
        $"First to 300 points wins! {(_surveyCountCache ??= _db.CountSurveys()):N0} surveys ready across 11 categories — enter Family 1 & Family 2 names, pick a category above (toggle 🔞 Adults Only on or off), and deal your first survey!";
    [ObservableProperty] private int _team1Score;
    [ObservableProperty] private int _team2Score;
    [ObservableProperty] private int _roundNumber;
    [ObservableProperty] private int _roundMultiplier = 1;
    [ObservableProperty] private int _roundBank;
    [ObservableProperty] private int _strikes;
    [ObservableProperty] private string _selectedCategory = "All Categories";
    [ObservableProperty] private bool _includeAdultOnly = true;
    [ObservableProperty] private string _currentQuestion = "Click 'Next Random Survey' (or pick one from Survey Bank) to start Round 1!";
    [ObservableProperty] private string _currentCategoryBadge = "READY";
    [ObservableProperty] private bool _hasActiveSurvey;
    [ObservableProperty] private bool _isGameOver;
    [ObservableProperty] private FeudGameFormat _selectedGameFormat = FeudGameFormat.ThreeOneX;
    [ObservableProperty] private bool _isFormatSelectable = true;
    [ObservableProperty] private bool _isTieGame;
    [ObservableProperty] private bool _isSuddenDeathActive;
    [ObservableProperty] private string _winnerBannerText = string.Empty;
    [ObservableProperty] private string _team1PointsToWinText = "300 to win";
    [ObservableProperty] private string _team2PointsToWinText = "300 to win";
    [ObservableProperty] private bool _canUndo;
    [ObservableProperty] private bool _isSoundEnabled = true;
    [ObservableProperty] private double _soundVolume = 0.85;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTimer3Selected))]
    [NotifyPropertyChangedFor(nameof(IsTimer5Selected))]
    [NotifyPropertyChangedFor(nameof(IsTimer10Selected))]
    [NotifyPropertyChangedFor(nameof(IsTimer15Selected))]
    [NotifyPropertyChangedFor(nameof(TimerActionButtonText))]
    private int _selectedTimerSeconds = 5;

    public bool IsTimer3Selected => SelectedTimerSeconds == 3;
    public bool IsTimer5Selected => SelectedTimerSeconds == 5;
    public bool IsTimer10Selected => SelectedTimerSeconds == 10;
    public bool IsTimer15Selected => SelectedTimerSeconds == 15;
    public bool IsAnswerTimerRunning => _audienceVm.IsCountdownRunning;
    public bool IsThemePlaying => _sound.IsThemePlaying;
    public string ThemeButtonText => _sound.IsThemePlaying ? "🎵 Fade Theme" : "🎵 Theme";
    public string TimerActionButtonText => _audienceVm.IsCountdownRunning
        ? $"⏹ Stop Timer ({_audienceVm.CountdownRemainingSeconds}s)"
        : $"⏱ Start {SelectedTimerSeconds}s Timer";

    public GameHostViewModel(
        FeudGameEngine engine,
        IFamilyFeudDatabaseService db,
        IFeudSoundService sound,
        AudienceDisplayViewModel audienceVm,
        FeudSettings settings,
        Action<string> notify,
        Action onHistoryChanged)
    {
        _engine = engine;
        _db = db;
        _sound = sound;
        _audienceVm = audienceVm;
        _settings = settings;
        _notify = notify;
        _onHistoryChanged = onHistoryChanged;

        _selectedGameFormat = settings.GameFormat;
        _engine.SetFormat(settings.GameFormat);
        _includeAdultOnly = settings.AllowAdultCategory;
        _isSoundEnabled = settings.EnableSoundEffects;
        _soundVolume = settings.SoundVolume;
        _selectedTimerSeconds = AudienceDisplayViewModel.NormalizeTimerSeconds(settings.AnswerTimerSeconds);
        _sound.IsEnabled = _isSoundEnabled;
        _sound.Volume = _soundVolume;

        _audienceVm.CountdownStateChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsAnswerTimerRunning));
            OnPropertyChanged(nameof(TimerActionButtonText));
        };

        _sound.ThemeStateChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsThemePlaying));
            OnPropertyChanged(nameof(ThemeButtonText));
        };

        ReloadCategories();
        RefreshFromEngine();
    }

    public void ApplySettings(FeudSettings settings)
    {
        _settings = settings;
        IncludeAdultOnly = settings.AllowAdultCategory;
        IsSoundEnabled = settings.EnableSoundEffects;
        SoundVolume = settings.SoundVolume;
        SelectedTimerSeconds = AudienceDisplayViewModel.NormalizeTimerSeconds(settings.AnswerTimerSeconds);
        SelectedGameFormat = settings.GameFormat;
        _sound.IsEnabled = IsSoundEnabled;
        _sound.Volume = SoundVolume;
        ReloadCategories();
        _audienceVm.SyncFromEngine(_engine, _settings);
    }

    partial void OnSelectedGameFormatChanged(FeudGameFormat value)
    {
        _settings.GameFormat = value;
        _db.SaveSettings(_settings);
        _engine.SetFormat(value); // takes effect now if no game is underway, otherwise at New Game
    }

    partial void OnIncludeAdultOnlyChanged(bool value)
    {
        _settings.AllowAdultCategory = value;
        _db.SaveSettings(_settings);
        ReloadCategories();
    }

    partial void OnIsSoundEnabledChanged(bool value)
    {
        _sound.IsEnabled = value;
        _settings.EnableSoundEffects = value;
        _db.SaveSettings(_settings);
    }

    private System.Windows.Threading.DispatcherTimer? _volumeSaveTimer;

    partial void OnSoundVolumeChanged(double value)
    {
        _sound.Volume = value;
        _settings.SoundVolume = value;
        // Debounce the disk write so dragging the slider doesn't hit SQLite on every tick.
        _volumeSaveTimer ??= new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _volumeSaveTimer.Tick -= OnVolumeSaveTick;
        _volumeSaveTimer.Tick += OnVolumeSaveTick;
        _volumeSaveTimer.Stop();
        _volumeSaveTimer.Start();
    }

    private void OnVolumeSaveTick(object? sender, EventArgs e)
    {
        _volumeSaveTimer?.Stop();
        _db.SaveSettings(_settings);
    }

    partial void OnTeam1NameChanged(string value)
    {
        _engine.Team1Name = string.IsNullOrWhiteSpace(value) ? "Family 1" : value.Trim();
        _audienceVm.SyncFromEngine(_engine, _settings);
    }

    partial void OnTeam2NameChanged(string value)
    {
        _engine.Team2Name = string.IsNullOrWhiteSpace(value) ? "Family 2" : value.Trim();
        _audienceVm.SyncFromEngine(_engine, _settings);
    }

    public void ReloadCategories()
    {
        string prev = SelectedCategory;
        Categories.Clear();
        Categories.Add("All Categories");
        foreach (var c in _db.GetCategories(IncludeAdultOnly))
        {
            Categories.Add(c);
        }
        SelectedCategory = Categories.Contains(prev) ? prev : "All Categories";
    }

    [RelayCommand]
    private void StartNewGame()
    {
        if (_engine.RoundNumber > 0 && !_engine.IsGameOver &&
            Confirm?.Invoke("A game is in progress. Start a new game and discard it without saving?") == false)
        {
            return;
        }
        _audienceVm.StopCountdown();
        _playedSurveyIds.Clear();
        _loadedSurveys.Clear();
        _savedHistoryRecordId = null;
        _engine.SetFormat(SelectedGameFormat);
        _engine.StartNewGame(Team1Name, Team2Name);
        _sound.PlayThemeSong();
        RefreshFromEngine();
        _notify($"Started new game (First to {FeudGameEngine.WinningScore} pts wins): {_engine.Team1Name} vs. {_engine.Team2Name}.");
    }

    public bool CanDealNextSurvey => !_engine.IsGameOver;

    [RelayCommand(CanExecute = nameof(CanDealNextSurvey))]
    private void NextRandomSurvey()
    {
        if (_engine.IsGameOver)
        {
            _notify($"Game is over ({_engine.WinnerName} won)! Click '🔄 New Game' to start the next game.");
            return;
        }

        var survey = _db.GetRandomSurvey(SelectedCategory, IncludeAdultOnly, _playedSurveyIds);
        if (survey == null)
        {
            _notify("No surveys found for the selected category.");
            return;
        }
        LoadSurveyIntoGame(survey);
    }

    public void LoadSurveyIntoGame(FeudSurvey survey)
    {
        if (_engine.IsGameOver)
        {
            _notify($"Game is over ({_engine.WinnerName} won)! Click '🔄 New Game' to start the next game.");
            return;
        }

        if (survey.IsSuddenDeath)
        {
            if (!_engine.IsTieGame)
            {
                _notify("⚠️ Sudden Death is only available after the 3x round when nobody has reached 300 points!");
                return;
            }
            if (HasUnawardedBank() && Confirm?.Invoke($"The current round has {_engine.RoundBank} banked points that haven't been awarded.\n\nStart Sudden Death anyway and discard them?") == false)
            {
                return;
            }
            _audienceVm.StopCountdown();
            _sound.FadeOutThemeSong(950);
            TrackLoaded(survey);
            _engine.LoadSuddenDeath(survey);
            _sound.PlayFaceOff();
            RefreshFromEngine();
            _notify($"⚡ SUDDEN DEATH TIE-BREAKER (Top Answer Only — 3x): {survey.Question}");
            return;
        }

        if (HasUnawardedBank() && Confirm?.Invoke($"The current round has {_engine.RoundBank} banked points that haven't been awarded to a family.\n\nDeal a new survey anyway and discard them?") == false)
        {
            return;
        }

        _audienceVm.StopCountdown();
        _sound.FadeOutThemeSong(950);
        TrackLoaded(survey);
        _engine.LoadSurvey(survey);
        _sound.PlayFaceOff();
        RefreshFromEngine();
        _notify($"Round {_engine.RoundNumber} ({_engine.RoundMultiplier}x): {survey.Question}");
    }

    private void TrackLoaded(FeudSurvey survey)
    {
        _playedSurveyIds.Add(survey.Id);
        _loadedSurveys.Add((survey.Id, survey.IsSuddenDeath ? "Sudden Death" : survey.Category));
        _db.IncrementSurveyPlayed(survey.Id);
    }

    private void UntrackLastLoaded()
    {
        if (_loadedSurveys.Count == 0) return;
        var last = _loadedSurveys[^1];
        _loadedSurveys.RemoveAt(_loadedSurveys.Count - 1);
        if (_loadedSurveys.All(l => l.Id != last.Id)) _playedSurveyIds.Remove(last.Id);
        _db.DecrementSurveyPlayed(last.Id);
    }

    private string PlayedCategoriesSummary()
    {
        var cats = _loadedSurveys.Select(l => l.Category).Distinct().ToList();
        return cats.Count == 0 ? SelectedCategory : string.Join(", ", cats);
    }

    private bool HasUnawardedBank() =>
        _engine.CurrentSurvey != null && _engine.RoundBank > 0 && _engine.Phase != FeudGamePhase.RoundComplete;

    public bool CanStartSuddenDeath => _engine.IsTieGame;

    [RelayCommand(CanExecute = nameof(CanStartSuddenDeath))]
    private void StartSuddenDeath()
    {
        if (!_engine.IsTieGame)
        {
            _notify("⚠️ Sudden Death is only available after the 3x round when nobody has reached 300 points!");
            return;
        }

        var survey = _db.GetRandomSuddenDeathSurvey(IncludeAdultOnly, _playedSurveyIds);
        if (survey == null)
        {
            _notify("No Sudden Death surveys found.");
            return;
        }

        LoadSurveyIntoGame(survey);
    }

    [RelayCommand]
    private void RevealAnswer(SurveyAnswer? answer)
    {
        if (answer == null) return;
        if (_engine.RevealAnswer(answer.Rank, addPoints: true))
        {
            _audienceVm.StopCountdown();
            _sound.PlayDing();
            RefreshFromEngine();
        }
    }

    [RelayCommand]
    private void RevealRank(string? rankText)
    {
        if (int.TryParse(rankText, out int rank))
        {
            RevealAnswer(CurrentAnswers.FirstOrDefault(a => a.Rank == rank));
        }
    }

    [RelayCommand]
    private void RevealRemaining()
    {
        bool hadUnrevealed = _engine.CurrentSurvey?.Answers.Any(a => !a.IsRevealed) == true;
        _engine.RevealAllRemainingWithoutPoints();
        if (hadUnrevealed)
        {
            _sound.PlayDing();
        }
        RefreshFromEngine();
        _notify("Revealed remaining unguessed answers.");
    }

    [RelayCommand]
    private void AddStrike()
    {
        if (_engine.CurrentSurvey == null || _engine.Phase is FeudGamePhase.RoundComplete or FeudGamePhase.GameOver) return;
        _audienceVm.StopCountdown();
        int strikes = _engine.AddStrike();
        _sound.PlayStrike();
        _audienceVm.FlashStrikeOverlay(strikes);
        RefreshFromEngine();
        if (strikes >= 3 && _engine.Phase == FeudGamePhase.StealAttempt)
        {
            _notify("❌❌❌ Three strikes! The other family gets ONE chance to steal the bank.");
        }
    }

    [RelayCommand]
    private void ClearStrikes()
    {
        _engine.ClearStrikes();
        RefreshFromEngine();
    }

    [RelayCommand]
    private void SetMultiplier(string? multStr)
    {
        if (int.TryParse(multStr, out int m))
        {
            _engine.SetMultiplier(m);
            RefreshFromEngine();
        }
    }

    [RelayCommand]
    private void SelectTimerDuration(string? secStr)
    {
        if (int.TryParse(secStr, out int sec))
        {
            SelectedTimerSeconds = AudienceDisplayViewModel.NormalizeTimerSeconds(sec);
            _settings.AnswerTimerSeconds = SelectedTimerSeconds;
            _db.SaveSettings(_settings);
        }
    }

    [RelayCommand]
    private void ToggleAnswerTimer()
    {
        if (_audienceVm.IsCountdownRunning)
        {
            _audienceVm.StopCountdown();
            _notify("Stopped answer countdown timer.");
        }
        else
        {
            _audienceVm.StartCountdown(SelectedTimerSeconds, _sound);
            _notify($"Started {SelectedTimerSeconds}-second answer countdown on Audience Screen.");
        }
    }

    [RelayCommand]
    private void AwardTeam1() => AwardBankAndCheckWinner(1);

    [RelayCommand]
    private void AwardTeam2() => AwardBankAndCheckWinner(2);

    private void AwardBankAndCheckWinner(int teamNumber)
    {
        if (_engine.CurrentSurvey == null || _engine.IsGameOver) return;
        if (_engine.Phase == FeudGamePhase.RoundComplete)
        {
            _notify("This round's bank was already awarded. Deal the next survey.");
            return;
        }
        _audienceVm.StopCountdown();

        bool gameWon = _engine.AwardBankToTeam(teamNumber);
        if (gameWon)
        {
            _sound.PlayWinnerFanfare();
            SaveCompletedGameToHistory();
            RefreshFromEngine();
            int winPts = Math.Max(_engine.Team1Score, _engine.Team2Score);
            _notify(_engine.IsSuddenDeathActive ? $"🏆 {_engine.WinnerName} WINS SUDDEN DEATH AND THE GAME!" : $"🏆 {_engine.WinnerName} REACHED {winPts} POINTS AND WINS THE GAME!");
            return;
        }

        _sound.PlayRoundWin();
        RefreshFromEngine();
        if (_engine.IsTieGame)
        {
            _notify("⚡ Nobody reached 300! Click '⚡ Sudden Death' to decide the game.");
        }
    }

    [RelayCommand]
    private void FinishGame()
    {
        if (_engine.IsGameOver)
        {
            _notify($"Game already finished ({_engine.WinnerName}). Click '🔄 New Game' for a new matchup.");
            return;
        }

        if (Confirm?.Invoke("Finish the game now and save it to History with the current scores?") == false) return;
        _audienceVm.StopCountdown();
        _engine.FinishGame();
        _sound.PlayWinnerFanfare();
        SaveCompletedGameToHistory();
        RefreshFromEngine();
        _notify($"Game saved to History! Winner: {_engine.WinnerName}");
    }

    private void SaveCompletedGameToHistory()
    {
        if (_savedHistoryRecordId.HasValue)
        {
            _db.DeleteGameRecord(_savedHistoryRecordId.Value);
        }

        _savedHistoryRecordId = _db.SaveGameRecord(new FeudGameRecord
        {
            PlayedUtc = DateTime.UtcNow,
            Team1Name = _engine.Team1Name,
            Team2Name = _engine.Team2Name,
            Team1Score = _engine.Team1Score,
            Team2Score = _engine.Team2Score,
            WinnerName = _engine.WinnerName,
            CategoryFilter = PlayedCategoriesSummary(),
            RoundsPlayed = _engine.RoundNumber
        });

        _onHistoryChanged();
    }

    [RelayCommand]
    private void Undo()
    {
        bool wasGameOver = _engine.IsGameOver;
        int roundsBefore = _engine.RoundNumber;
        if (_engine.Undo())
        {
            if (_engine.RoundNumber < roundsBefore) UntrackLastLoaded();
            if (wasGameOver && !_engine.IsGameOver)
            {
                _sound.StopThemeSong();
                if (_savedHistoryRecordId.HasValue)
                {
                    _db.DeleteGameRecord(_savedHistoryRecordId.Value);
                    _savedHistoryRecordId = null;
                    _onHistoryChanged();
                }
            }
            RefreshFromEngine();
        }
    }

    [RelayCommand]
    private void ToggleThemeSong()
    {
        if (_sound.IsThemePlaying)
        {
            _sound.FadeOutThemeSong(950);
            _notify("Fading out Family Feud theme song...");
        }
        else
        {
            _sound.PlayThemeSong();
            _notify("Playing Family Feud theme song.");
        }
    }

    [RelayCommand] private void SfxDing() => _sound.PlayDing();
    [RelayCommand] private void SfxStrike() { _sound.PlayStrike(); _audienceVm.FlashStrikeOverlay(Math.Max(1, Strikes)); }
    [RelayCommand] private void SfxFaceOff() => _sound.PlayFaceOff();
    [RelayCommand] private void SfxWin() => _sound.PlayWinnerFanfare();
    [RelayCommand] private void SfxStopAll() { _sound.StopAll(); _notify("Stopped all active audio."); }

    private void RefreshFromEngine()
    {
        Team1Score = _engine.Team1Score;
        Team2Score = _engine.Team2Score;
        RoundNumber = _engine.RoundNumber;
        RoundMultiplier = _engine.RoundMultiplier;
        RoundBank = _engine.RoundBank;
        Strikes = _engine.Strikes;
        CanUndo = _engine.CanUndo;
        HasActiveSurvey = _engine.CurrentSurvey != null;
        IsGameOver = _engine.IsGameOver;
        IsFormatSelectable = _engine.RoundNumber == 0 || _engine.IsGameOver;
        IsTieGame = _engine.IsTieGame;
        IsSuddenDeathActive = _engine.IsSuddenDeathActive;
        NextRandomSurveyCommand.NotifyCanExecuteChanged();
        StartSuddenDeathCommand.NotifyCanExecuteChanged();

        Team1PointsToWinText = IsGameOver && _engine.WinnerTeam == 1
            ? "🏆 WINNER!"
            : $"{Math.Max(0, FeudGameEngine.WinningScore - Team1Score)} pts to {FeudGameEngine.WinningScore}";
        Team2PointsToWinText = IsGameOver && _engine.WinnerTeam == 2
            ? "🏆 WINNER!"
            : $"{Math.Max(0, FeudGameEngine.WinningScore - Team2Score)} pts to {FeudGameEngine.WinningScore}";

        WinnerBannerText = IsGameOver
            ? (_engine.WinnerTeam == 0
                ? $"🤝 TIE GAME ({_engine.Team1Score} – {_engine.Team2Score})"
                : _engine.IsSuddenDeathActive
                    ? $"🏆 {_engine.WinnerName.ToUpperInvariant()} WINS SUDDEN DEATH! 🏆"
                    : $"🏆 {_engine.WinnerName.ToUpperInvariant()} WINS WITH {Math.Max(_engine.Team1Score, _engine.Team2Score)} POINTS! 🏆")
            : string.Empty;

        if (_engine.CurrentSurvey != null)
        {
            CurrentQuestion = _engine.CurrentSurvey.Question;
            CurrentCategoryBadge = _engine.CurrentSurvey.CategoryBadge;
        }
        else
        {
            CurrentQuestion = "Click 'Next Random Survey' (or pick one from Survey Bank) to start!";
            CurrentCategoryBadge = "READY";
        }

        CurrentAnswers.Clear();
        if (_engine.CurrentSurvey != null)
        {
            foreach (var a in _engine.CurrentSurvey.Answers) CurrentAnswers.Add(a);
        }

        EventLog.Clear();
        foreach (var e in _engine.EventLog.Take(40)) EventLog.Add(e);

        _audienceVm.SyncFromEngine(_engine, _settings);
    }
}
