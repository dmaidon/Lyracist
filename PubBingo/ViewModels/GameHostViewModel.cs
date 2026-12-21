// Edited on Dec 20, 2026 @ 12:22:00 -> Hold game automatically when a mobile player gets a Bingo so no more numbers can be drawn
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyracist.Shared;
using PubBingo.Models;
using PubBingo.Services;

namespace PubBingo.ViewModels;

public partial class GameHostViewModel : ObservableObject
{
    private readonly BingoGameEngine _engine;
    private readonly IPubBingoDatabaseService _db;
    private readonly IBingoSoundService _sound;
    private readonly AudienceDisplayViewModel _audienceVm;
    private BingoSettings _settings;
    private readonly Action<string> _notify;
    private readonly Action _onHistoryChanged;

    private readonly Dictionary<int, MasterBoardBallItem> _hostBallByNumber = [];
    private DispatcherTimer? _rollAnimationTimer;
    private DispatcherTimer? _autoCallTimer;
    private long? _lastSavedHistoryId;

    public Func<string, bool>? Confirm { get; set; }
    public Action? OnBallCommitted { get; set; }

    public ObservableCollection<BingoPatternDefinition> AvailablePatterns { get; } = [];
    public ObservableCollection<PatternCellItem> PatternPreviewCells { get; } = [];
    public ObservableCollection<MasterBoardBallItem> HostBallsB { get; } = [];
    public ObservableCollection<MasterBoardBallItem> HostBallsI { get; } = [];
    public ObservableCollection<MasterBoardBallItem> HostBallsN { get; } = [];
    public ObservableCollection<MasterBoardBallItem> HostBallsG { get; } = [];
    public ObservableCollection<MasterBoardBallItem> HostBallsO { get; } = [];
    public ObservableCollection<RecentCallChip> CallHistoryChips { get; } = [];

    [ObservableProperty] private BingoPatternDefinition? _selectedPattern;
    [ObservableProperty] private int _gameNumber = 1;
    [ObservableProperty] private string _prizeText;
    [ObservableProperty] private bool _freeSpaceWild;
    [ObservableProperty] private bool _animateBallRoll;

    [ObservableProperty] private string _currentBallLetter = "BINGO";
    [ObservableProperty] private string _currentBallNumberText = "—";
    [ObservableProperty] private string _currentBallSubtitle = "Click 'SELECT NUMBER' (or Spacebar) to draw!";
    [ObservableProperty] private string _currentBallAccentHex = "#F59E0B";

    [ObservableProperty] private int _calledCount;
    [ObservableProperty] private int _remainingCount = 75;
    [ObservableProperty] private bool _isRolling;
    [ObservableProperty] private bool _isBingoClaimed;
    [ObservableProperty] private bool _isGameOver;
    [ObservableProperty] private bool _canSelectNumber = true;
    [ObservableProperty] private bool _canUndo;
    [ObservableProperty] private bool _canHoldBingo;

    // Auto-Call optional timer
    [ObservableProperty] private bool _isAutoCallRunning;
    [ObservableProperty] private int _autoCallIntervalSeconds;
    [ObservableProperty] private int _autoCallSecondsRemaining;
    public int[] AutoCallIntervalOptions { get; } = [4, 6, 8, 10, 12, 15];

    // Quick Card Number Verifier & Winner Entry
    [ObservableProperty] private string _verifyNumbersInput = string.Empty;
    [ObservableProperty] private string _verificationResultText = "Type numbers from a player's card (e.g. 4, 19, 48, 72) to instantly verify.";
    [ObservableProperty] private string _verificationBadgeHex = "#9CA3AF";
    [ObservableProperty] private string _winnerNameInput = string.Empty;

    // Live Sound Volume
    [ObservableProperty] private bool _isSoundEnabled;
    [ObservableProperty] private double _soundVolume;

    public GameHostViewModel(
        BingoGameEngine engine,
        IPubBingoDatabaseService db,
        IBingoSoundService sound,
        AudienceDisplayViewModel audienceVm,
        BingoSettings settings,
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

        _prizeText = settings.DefaultPrizeText;
        _freeSpaceWild = settings.FreeSpaceWild;
        _animateBallRoll = settings.AnimateBallRoll;
        _autoCallIntervalSeconds = settings.AutoCallIntervalSeconds <= 0 ? 6 : settings.AutoCallIntervalSeconds;
        _isSoundEnabled = settings.EnableSoundEffects;
        _soundVolume = settings.SoundVolume;

        _sound.IsEnabled = _isSoundEnabled;
        _sound.Volume = _soundVolume;

        _engine.PrizeText = _prizeText;
        _engine.FreeSpaceWild = _freeSpaceWild;

        BuildHostMasterBoard();
        BuildPatternPreviewCells();
        ReloadPatterns(settings.LastPatternKey);
        SyncUiFromEngine();
    }

    private void BuildHostMasterBoard()
    {
        for (int n = 1; n <= 75; n++)
        {
            var item = new MasterBoardBallItem { Number = n };
            _hostBallByNumber[n] = item;
            switch (item.Letter)
            {
                case BingoLetter.B: HostBallsB.Add(item); break;
                case BingoLetter.I: HostBallsI.Add(item); break;
                case BingoLetter.N: HostBallsN.Add(item); break;
                case BingoLetter.G: HostBallsG.Add(item); break;
                case BingoLetter.O: HostBallsO.Add(item); break;
            }
        }
    }

    private void BuildPatternPreviewCells()
    {
        PatternPreviewCells.Clear();
        for (int r = 0; r < 5; r++)
        {
            for (int c = 0; c < 5; c++)
            {
                PatternPreviewCells.Add(new PatternCellItem { Row = r, Column = c });
            }
        }
    }

    public void ReloadPatterns(string? preferredKey = null)
    {
        string targetKey = preferredKey ?? SelectedPattern?.Key ?? _settings.LastPatternKey;
        var list = _db.GetAllPatterns();
        AvailablePatterns.Clear();
        foreach (var p in list) AvailablePatterns.Add(p);

        var match = AvailablePatterns.FirstOrDefault(p => string.Equals(p.Key, targetKey, StringComparison.OrdinalIgnoreCase))
            ?? AvailablePatterns.FirstOrDefault();

        if (match != null)
        {
            SelectedPattern = match;
        }
    }

    public void LoadPatternIntoGame(BingoPatternDefinition pattern)
    {
        ReloadPatterns(pattern.Key);
        var match = AvailablePatterns.FirstOrDefault(p => string.Equals(p.Key, pattern.Key, StringComparison.OrdinalIgnoreCase));
        if (match != null)
        {
            SelectedPattern = match;
        }
    }

    partial void OnSelectedPatternChanged(BingoPatternDefinition? value)
    {
        if (value == null) return;
        _engine.SetPattern(value);
        _settings.LastPatternKey = value.Key;
        _db.SaveSettings(_settings);
        SyncUiFromEngine();
        _notify($"Active Game Pattern: {value.Name} — {value.ShortRule}");
    }

    partial void OnPrizeTextChanged(string value)
    {
        _engine.PrizeText = value;
        _audienceVm.SyncFromEngine(_engine, _settings);
    }

    partial void OnFreeSpaceWildChanged(bool value)
    {
        _engine.FreeSpaceWild = value;
        _settings.FreeSpaceWild = value;
        _db.SaveSettings(_settings);
        SyncUiFromEngine();
    }

    partial void OnAnimateBallRollChanged(bool value)
    {
        _settings.AnimateBallRoll = value;
        _db.SaveSettings(_settings);
    }

    partial void OnIsSoundEnabledChanged(bool value)
    {
        _sound.IsEnabled = value;
        _settings.EnableSoundEffects = value;
        _db.SaveSettings(_settings);
    }

    partial void OnSoundVolumeChanged(double value)
    {
        _sound.Volume = value;
        _settings.SoundVolume = Math.Clamp(value, 0.0, 1.0);
    }

    partial void OnVerifyNumbersInputChanged(string value) => RunVerification(value);

    public void ApplySettings(BingoSettings updated)
    {
        _settings = updated;
        IsSoundEnabled = updated.EnableSoundEffects;
        SoundVolume = updated.SoundVolume;
        AnimateBallRoll = updated.AnimateBallRoll;
        FreeSpaceWild = updated.FreeSpaceWild;
        if (_engine.CalledCount == 0 && !string.IsNullOrWhiteSpace(updated.DefaultPrizeText))
        {
            PrizeText = updated.DefaultPrizeText;
        }
        SyncUiFromEngine();
    }

    /// <summary>
    /// Primary host action: selects the next random number 1-75 (with optional brief cage tumble animation).
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanExecuteSelectNumber))]
    public void SelectNumber()
    {
        if (!CanExecuteSelectNumber()) return;

        if (!AnimateBallRoll)
        {
            CommitDrawNextBall();
            return;
        }

        StartBallRollAnimation();
    }

    private bool CanExecuteSelectNumber() => !IsRolling && _engine.CanSelectNextBall;

    private void StartBallRollAnimation()
    {
        _rollAnimationTimer?.Stop();
        IsRolling = true;
        UpdateCommandStates();

        int ticksRemaining = 7; // ~560ms punchy pub ball tumble
        _rollAnimationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _rollAnimationTimer.Tick += (_, _) =>
        {
            ticksRemaining--;
            if (ticksRemaining <= 0)
            {
                _rollAnimationTimer?.Stop();
                IsRolling = false;
                CommitDrawNextBall();
                return;
            }

            int preview = PickRandomUncalledPreview();
            CurrentBallLetter = BingoBallHelper.GetLetterString(preview);
            CurrentBallNumberText = preview.ToString();
            CurrentBallSubtitle = "Tumbling Bingo Cage...";
            CurrentBallAccentHex = BingoBallHelper.GetColumnAccentHex(preview);
            _audienceVm.ShowRollingBall(preview);
            _sound.PlayBallRollTick();
        };
        _rollAnimationTimer.Start();
    }

    private int PickRandomUncalledPreview()
    {
        for (int tries = 0; tries < 10; tries++)
        {
            int candidate = RandomNumberGenerator.GetInt32(1, 76);
            if (!_engine.IsNumberCalled(candidate)) return candidate;
        }
        return RandomNumberGenerator.GetInt32(1, 76);
    }

    public int? DrawNextNumberImmediate()
    {
        _rollAnimationTimer?.Stop();
        IsRolling = false;
        return CommitDrawNextBall();
    }

    private int? CommitDrawNextBall()
    {
        int? drawn = _engine.SelectNextNumber();
        if (!drawn.HasValue)
        {
            StopAutoCall();
            SyncUiFromEngine();
            return null;
        }

        _lastSavedHistoryId = null;
        _sound.PlayBallPop();
        SyncUiFromEngine();
        RunVerification(VerifyNumbersInput);
        _notify($"Called {BingoBallHelper.FormatCall(drawn.Value)}  (Ball #{_engine.CalledCount} of 75)");
        OnBallCommitted?.Invoke();

        if (_engine.RemainingCount == 0)
        {
            StopAutoCall();
        }
        return drawn;
    }

    /// <summary>
    /// Allows the host to click a specific ball on the master board (e.g. physical cage mirror mode).
    /// </summary>
    [RelayCommand]
    public void ManualCallBall(MasterBoardBallItem? item)
    {
        if (item == null || IsRolling) return;
        if (_engine.IsNumberCalled(item.Number))
        {
            _notify($"{item.CallCode} was already called (#{_engine.GetCallOrder(item.Number)}).");
            return;
        }

        if (_engine.CallSpecificNumber(item.Number))
        {
            _lastSavedHistoryId = null;
            _sound.PlayBallPop();
            SyncUiFromEngine();
            RunVerification(VerifyNumbersInput);
            _notify($"Manually called {item.CallCode}  (Ball #{_engine.CalledCount} of 75)");
            OnBallCommitted?.Invoke();
        }
    }

    [RelayCommand]
    public void ToggleAutoCall()
    {
        if (IsAutoCallRunning)
        {
            StopAutoCall();
            _notify("Auto-Caller stopped — back to manual Select Number.");
            return;
        }

        if (!_engine.CanSelectNextBall) return;

        _settings.AutoCallIntervalSeconds = AutoCallIntervalSeconds;
        _db.SaveSettings(_settings);

        IsAutoCallRunning = true;
        AutoCallSecondsRemaining = AutoCallIntervalSeconds;
        _autoCallTimer?.Stop();
        _autoCallTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _autoCallTimer.Tick += (_, _) =>
        {
            if (!_engine.CanSelectNextBall)
            {
                StopAutoCall();
                return;
            }
            if (IsRolling) return;

            AutoCallSecondsRemaining--;
            if (AutoCallSecondsRemaining <= 0)
            {
                AutoCallSecondsRemaining = AutoCallIntervalSeconds;
                SelectNumber();
            }
        };
        _autoCallTimer.Start();
        _notify($"Auto-Caller active: drawing a ball every {AutoCallIntervalSeconds}s.");
    }

    public void StopAutoCall()
    {
        _autoCallTimer?.Stop();
        IsAutoCallRunning = false;
        AutoCallSecondsRemaining = 0;
    }

    [RelayCommand]
    public void HoldBingoClaim()
    {
        if (_engine.CalledCount == 0 || _engine.IsGameOver) return;
        StopAutoCall();
        _rollAnimationTimer?.Stop();
        IsRolling = false;

        _engine.HoldForBingoClaim();
        _sound.PlayBingoClaimAlert();
        SyncUiFromEngine();
        _notify("🚨 BINGO CLAIMED! Game held — verify the player's card below.");
    }

    [RelayCommand]
    public void FalseAlarmResume()
    {
        if (!_engine.IsBingoClaimed) return;
        _engine.FalseAlarmResumeGame();
        _sound.PlayFalseAlarmBuzzer();
        SyncUiFromEngine();
        _notify("❌ False Bingo! Resuming game — click Select Number for next ball.");
    }

    [RelayCommand]
    public void ConfirmBingoWinner()
    {
        if (_engine.IsGameOver) return;
        if (_engine.CalledCount == 0)
        {
            _notify("Call at least one ball before declaring a Bingo winner.");
            return;
        }

        StopAutoCall();
        _rollAnimationTimer?.Stop();
        IsRolling = false;

        string formattedWinner = string.IsNullOrWhiteSpace(WinnerNameInput)
            ? "Lucky Bingo Winner"
            : NameFormatting.ProperCase(WinnerNameInput.Trim());

        WinnerNameInput = formattedWinner;
        _engine.ConfirmWinner(formattedWinner);
        _sound.PlayWinnerFanfare();

        var record = new BingoGameRecord
        {
            PlayedUtc = DateTime.UtcNow,
            GameNumber = _engine.GameNumber,
            PatternName = _engine.CurrentPattern.Name,
            WinnerName = formattedWinner,
            PrizeText = PrizeText,
            BallsCalledCount = _engine.CalledCount,
            WinningBallCall = _engine.CurrentBall.HasValue ? BingoBallHelper.FormatCall(_engine.CurrentBall.Value) : "—",
            CalledNumbersCsv = string.Join(",", _engine.CalledNumbers.Select(BingoBallHelper.FormatCall)),
            VenueName = _settings.VenueName
        };
        _lastSavedHistoryId = _db.SaveGameRecord(record);
        _onHistoryChanged();

        SyncUiFromEngine();
        _notify($"🏆 Official BINGO! {formattedWinner} wins {PrizeText} in {_engine.CalledCount} balls!");
    }

    [RelayCommand]
    public void StartNewGame()
    {
        if (_engine.CalledCount > 0 && !_engine.IsGameOver)
        {
            if (Confirm != null && !Confirm($"Clear the current board ({_engine.CalledCount} balls called) and start a fresh Bingo game?"))
            {
                return;
            }
        }

        StopAutoCall();
        _rollAnimationTimer?.Stop();
        IsRolling = false;

        bool advanceNumber = _engine.CalledCount > 0 || _engine.IsGameOver;
        _engine.StartNewGame(SelectedPattern, incrementGameNumber: advanceNumber);
        _lastSavedHistoryId = null;
        WinnerNameInput = string.Empty;
        VerifyNumbersInput = string.Empty;
        _sound.PlayNewGameChime();
        SyncUiFromEngine();
        _notify($"Started Game #{_engine.GameNumber} ({_engine.CurrentPattern.Name}). Ready to call first ball!");
    }

    [RelayCommand]
    public void UndoLastAction()
    {
        if (!_engine.CanUndo || IsRolling) return;
        StopAutoCall();
        bool wasGameOver = _engine.IsGameOver;

        if (_engine.Undo())
        {
            if (wasGameOver && !_engine.IsGameOver && _lastSavedHistoryId.HasValue)
            {
                _db.DeleteGameRecord(_lastSavedHistoryId.Value);
                _lastSavedHistoryId = null;
                _onHistoryChanged();
            }

            SyncUiFromEngine();
            RunVerification(VerifyNumbersInput);
            _notify("↩ Undid last Bingo action.");
        }
    }

    [RelayCommand]
    public void ClearVerifier()
    {
        VerifyNumbersInput = string.Empty;
    }

    // Soundboard quick buttons
    [RelayCommand] private void PlayPopSfx() => _sound.PlayBallPop();
    [RelayCommand] private void PlayClaimSfx() => _sound.PlayBingoClaimAlert();
    [RelayCommand] private void PlayFalseAlarmSfx() => _sound.PlayFalseAlarmBuzzer();
    [RelayCommand] private void PlayWinnerSfx() => _sound.PlayWinnerFanfare();

    private void RunVerification(string? rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            VerificationResultText = "Type numbers from a player's card (e.g. 4, 19, 48, 72) to instantly verify.";
            VerificationBadgeHex = "#9CA3AF";
            return;
        }

        var tokens = rawInput.Split([' ', ',', ';', '-', '\t', '\r', '\n', '/'], StringSplitOptions.RemoveEmptyEntries);
        var numbers = new List<int>();
        var outOfRange = new List<string>();
        var unreadable = new List<string>();

        foreach (string tok in tokens)
        {
            // Support "B12" or "O-75" or plain "12"
            string trimmed = tok.Trim();
            if (trimmed.Length > 1 && "BINGObingo".Contains(trimmed[0]) && char.IsDigit(trimmed[1]))
            {
                trimmed = trimmed[1..];
            }

            if (int.TryParse(trimmed, out int n))
            {
                if (n is >= 1 and <= 75)
                    numbers.Add(n);
                else
                    outOfRange.Add(tok);
            }
            else if (!(trimmed.Length == 1 && "BINGObingo".Contains(trimmed[0])))
            {
                // A lone column letter (from "B-12") is fine; anything else is a typo.
                unreadable.Add(tok);
            }
        }

        if (unreadable.Count > 0)
        {
            VerificationResultText = $"⚠️ Can't read: {string.Join(", ", unreadable)} — fix before verifying.";
            VerificationBadgeHex = "#F59E0B";
            return;
        }

        if (numbers.Count == 0 && outOfRange.Count == 0)
        {
            VerificationResultText = "Enter 1–75 ball numbers separated by spaces or commas.";
            VerificationBadgeHex = "#9CA3AF";
            return;
        }

        if (outOfRange.Count > 0)
        {
            VerificationResultText = $"⚠️ Out of 1–75 range: {string.Join(", ", outOfRange)}";
            VerificationBadgeHex = "#F59E0B";
            return;
        }

        var result = _engine.VerifyNumbers(numbers);
        if (result.IsAllValid)
        {
            string formatted = string.Join(", ", result.CalledMatches.Select(BingoBallHelper.FormatCall));
            VerificationResultText = $"✅ ALL {result.CalledMatches.Count} NUMBERS VERIFIED CALLED! ({formatted})";
            VerificationBadgeHex = "#34D399";
        }
        else
        {
            string missing = string.Join(", ", result.UncalledNumbers.Select(BingoBallHelper.FormatCall));
            VerificationResultText = $"❌ NOT CALLED ({result.UncalledNumbers.Count}): {missing}";
            VerificationBadgeHex = "#F87171";
        }
    }

    private void SyncUiFromEngine()
    {
        GameNumber = _engine.GameNumber;
        CalledCount = _engine.CalledCount;
        RemainingCount = _engine.RemainingCount;
        IsBingoClaimed = _engine.IsBingoClaimed;
        IsGameOver = _engine.IsGameOver;

        for (int i = 0; i < 25; i++)
        {
            bool active = i < _engine.CurrentPattern.Cells.Length && _engine.CurrentPattern.Cells[i];
            PatternPreviewCells[i].IsActive = active;
            PatternPreviewCells[i].IsFreeSpaceActive = PatternPreviewCells[i].IsCenterFree && _engine.FreeSpaceWild;
        }

        int? current = _engine.CurrentBall;
        for (int n = 1; n <= 75; n++)
        {
            var ball = _hostBallByNumber[n];
            bool called = _engine.IsNumberCalled(n);
            ball.IsCalled = called;
            ball.IsCurrentCall = current.HasValue && current.Value == n;
            ball.CallOrder = called ? _engine.GetCallOrder(n) : 0;
        }

        if (current.HasValue)
        {
            CurrentBallLetter = BingoBallHelper.GetLetterString(current.Value);
            CurrentBallNumberText = current.Value.ToString();
            CurrentBallSubtitle = $"Ball #{_engine.CalledCount} of 75  •  {BingoBallHelper.FormatCall(current.Value)}";
            CurrentBallAccentHex = BingoBallHelper.GetColumnAccentHex(current.Value);
        }
        else
        {
            CurrentBallLetter = "BINGO";
            CurrentBallNumberText = "—";
            CurrentBallSubtitle = "Click 'SELECT NUMBER' (or Spacebar) to draw!";
            CurrentBallAccentHex = "#F59E0B";
        }

        CallHistoryChips.Clear();
        var calledList = _engine.CalledNumbers;
        for (int idx = calledList.Count - 1; idx >= 0; idx--)
        {
            CallHistoryChips.Add(new RecentCallChip
            {
                Number = calledList[idx],
                CallOrder = idx + 1
            });
        }

        UpdateCommandStates();
        _audienceVm.SyncFromEngine(_engine, _settings);
    }

    private void UpdateCommandStates()
    {
        CanSelectNumber = !IsRolling && _engine.CanSelectNextBall;
        CanUndo = !IsRolling && _engine.CanUndo;
        CanHoldBingo = !IsRolling && _engine.CalledCount > 0 && !_engine.IsBingoClaimed && !_engine.IsGameOver;
        SelectNumberCommand.NotifyCanExecuteChanged();
    }
}
