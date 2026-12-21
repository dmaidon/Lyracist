// Edited on Dec 21, 2026 @ 08:52:00 -> Add Pre-Game Sign-Up Banner & QR code properties for Audience Screen
using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using FamilyFeud.Models;
using FamilyFeud.Services;

namespace FamilyFeud.ViewModels;

public partial class AudienceBoardSlot : ObservableObject
{
    public int SlotNumber { get; init; }

    [ObservableProperty] private bool _hasAnswer;
    [ObservableProperty] private string _answerText = string.Empty;
    [ObservableProperty] private int _points;
    [ObservableProperty] private bool _isRevealed;
}

public partial class AudienceDisplayViewModel : ObservableObject
{
    public static readonly int[] AllowedTimerDurations = [3, 5, 10, 15];

    private DispatcherTimer? _strikeTimer;
    private DispatcherTimer? _countdownTimer;
    private DispatcherTimer? _expiredHideTimer;
    private DateTime _countdownDeadlineUtc;
    private int _countdownTotalSeconds = 5;
    private IFeudSoundService? _activeCountdownSound;

    public ObservableCollection<AudienceBoardSlot> LeftSlots { get; } = [];
    public ObservableCollection<AudienceBoardSlot> RightSlots { get; } = [];

    [ObservableProperty] private string _venueName = "Live Game Night";
    [ObservableProperty] private string _hostName = "DJ Host";
    [ObservableProperty] private string _team1Name = "Family 1";
    [ObservableProperty] private string _team2Name = "Family 2";
    [ObservableProperty] private int _team1Score;
    [ObservableProperty] private int _team2Score;
    [ObservableProperty] private int _roundNumber;
    [ObservableProperty] private int _roundMultiplier = 1;
    [ObservableProperty] private int _roundBank;
    [ObservableProperty] private int _strikes;
    [ObservableProperty] private string _questionText = "WELCOME TO FAMILY FEUD!";
    [ObservableProperty] private string _categoryText = "GET READY TO PLAY";
    [ObservableProperty] private bool _isGameOver;
    [ObservableProperty] private bool _isTeam1Winner;
    [ObservableProperty] private bool _isTeam2Winner;
    [ObservableProperty] private string _team1TargetText = "300 TO WIN";
    [ObservableProperty] private string _team2TargetText = "300 TO WIN";
    [ObservableProperty] private bool _isSuddenDeathRound;
    [ObservableProperty] private bool _isNormalRound = true;
    [ObservableProperty] private bool _isSuddenDeathRevealed;
    [ObservableProperty] private string _suddenDeathAnswerText = string.Empty;
    [ObservableProperty] private int _suddenDeathPoints;
    [ObservableProperty] private string _winnerText = string.Empty;
    [ObservableProperty] private bool _isStrikeOverlayVisible;
    [ObservableProperty] private string _strikeOverlayText = "❌";

    // Answer Countdown Timer properties
    [ObservableProperty] private bool _isCountdownVisible;
    [ObservableProperty] private bool _isCountdownRunning;
    [ObservableProperty] private bool _isCountdownExpired;
    [ObservableProperty] private bool _isCountdownUrgent;
    [ObservableProperty] private int _countdownRemainingSeconds;
    [ObservableProperty] private string _countdownDisplayText = string.Empty;
    [ObservableProperty] private double _countdownProgressRatio = 1.0;

    // Pre-Game Sign-Up Banner & QR Code properties
    [ObservableProperty] private bool _isPreGameBannerVisible;
    [ObservableProperty] private string _preGameJoinUrl = string.Empty;
    [ObservableProperty] private ImageSource? _preGameQrImage;
    [ObservableProperty] private int _preGamePoolCount;

    public event EventHandler? CountdownStateChanged;

    public bool HasStrike1 => Strikes >= 1;
    public bool HasStrike2 => Strikes >= 2;
    public bool HasStrike3 => Strikes >= 3;
    public string MultiplierBadge => $"{RoundMultiplier}x";

    public AudienceDisplayViewModel()
    {
        for (int i = 1; i <= 4; i++) LeftSlots.Add(new AudienceBoardSlot { SlotNumber = i });
        for (int i = 5; i <= 8; i++) RightSlots.Add(new AudienceBoardSlot { SlotNumber = i });
    }

    public static int NormalizeTimerSeconds(int requested) =>
        AllowedTimerDurations.Contains(requested) ? requested : 5;

    public void StartCountdown(int seconds, IFeudSoundService? sound = null)
    {
        int duration = NormalizeTimerSeconds(seconds);
        _expiredHideTimer?.Stop();
        _countdownTimer?.Stop();

        _activeCountdownSound = sound;
        _countdownTotalSeconds = duration;
        _countdownDeadlineUtc = DateTime.UtcNow.AddSeconds(duration);

        CountdownRemainingSeconds = duration;
        CountdownDisplayText = duration.ToString();
        CountdownProgressRatio = 1.0;
        IsCountdownExpired = false;
        IsCountdownUrgent = duration <= 3;
        IsCountdownRunning = true;
        IsCountdownVisible = true;

        CountdownStateChanged?.Invoke(this, EventArgs.Empty);

        _countdownTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _countdownTimer.Tick -= OnCountdownTick;
        _countdownTimer.Tick += OnCountdownTick;
        _countdownTimer.Start();
    }

    public void StopCountdown()
    {
        _countdownTimer?.Stop();
        _expiredHideTimer?.Stop();
        bool wasActive = IsCountdownVisible || IsCountdownRunning;
        IsCountdownRunning = false;
        IsCountdownExpired = false;
        IsCountdownVisible = false;
        CountdownRemainingSeconds = 0;
        CountdownDisplayText = string.Empty;
        CountdownProgressRatio = 0.0;
        if (wasActive)
        {
            CountdownStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void UpdateCountdownRemaining(double remainingSeconds)
    {
        if (!IsCountdownRunning) return;

        if (remainingSeconds <= 0)
        {
            _countdownTimer?.Stop();
            IsCountdownRunning = false;
            IsCountdownExpired = true;
            IsCountdownUrgent = true;
            CountdownRemainingSeconds = 0;
            CountdownProgressRatio = 0.0;
            CountdownDisplayText = "TIME'S UP!";
            _activeCountdownSound?.PlayTimeUp();
            CountdownStateChanged?.Invoke(this, EventArgs.Empty);

            _expiredHideTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            _expiredHideTimer.Tick -= OnExpiredHideTick;
            _expiredHideTimer.Tick += OnExpiredHideTick;
            _expiredHideTimer.Stop();
            _expiredHideTimer.Start();
            return;
        }

        int wholeLeft = Math.Max(1, (int)Math.Ceiling(remainingSeconds));
        bool droppedSecond = wholeLeft < CountdownRemainingSeconds;
        CountdownRemainingSeconds = wholeLeft;
        CountdownDisplayText = wholeLeft.ToString();
        CountdownProgressRatio = Math.Clamp(remainingSeconds / _countdownTotalSeconds, 0.0, 1.0);
        IsCountdownUrgent = wholeLeft <= 3;

        if (droppedSecond)
        {
            CountdownStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnCountdownTick(object? sender, EventArgs e)
    {
        double remaining = (_countdownDeadlineUtc - DateTime.UtcNow).TotalSeconds;
        UpdateCountdownRemaining(remaining);
    }

    private void OnExpiredHideTick(object? sender, EventArgs e)
    {
        _expiredHideTimer?.Stop();
        IsCountdownVisible = false;
        IsCountdownExpired = false;
        CountdownStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SyncFromEngine(FeudGameEngine engine, FeudSettings settings)
    {
        VenueName = string.IsNullOrWhiteSpace(settings.VenueName) ? "Live Game Night" : settings.VenueName;
        HostName = string.IsNullOrWhiteSpace(settings.HostName) ? "DJ Host" : settings.HostName;
        Team1Name = engine.Team1Name;
        Team2Name = engine.Team2Name;
        Team1Score = engine.Team1Score;
        Team2Score = engine.Team2Score;
        RoundNumber = engine.RoundNumber;
        RoundMultiplier = engine.RoundMultiplier;
        RoundBank = engine.RoundBank;
        Strikes = engine.Strikes;
        OnPropertyChanged(nameof(HasStrike1));
        OnPropertyChanged(nameof(HasStrike2));
        OnPropertyChanged(nameof(HasStrike3));
        OnPropertyChanged(nameof(MultiplierBadge));

        IsGameOver = engine.Phase == FeudGamePhase.GameOver;
        IsTeam1Winner = IsGameOver && engine.WinnerTeam == 1;
        IsTeam2Winner = IsGameOver && engine.WinnerTeam == 2;
        Team1TargetText = IsTeam1Winner
            ? "🏆 CHAMPIONS!"
            : $"{Math.Max(0, FeudGameEngine.WinningScore - engine.Team1Score)} PTS TO {FeudGameEngine.WinningScore}";
        Team2TargetText = IsTeam2Winner
            ? "🏆 CHAMPIONS!"
            : $"{Math.Max(0, FeudGameEngine.WinningScore - engine.Team2Score)} PTS TO {FeudGameEngine.WinningScore}";

        if (IsGameOver)
        {
            int topScore = Math.Max(engine.Team1Score, engine.Team2Score);
            WinnerText = engine.WinnerTeam == 1 ? $"🏆 {engine.Team1Name.ToUpperInvariant()} WINS ({topScore} PTS)!"
                : engine.WinnerTeam == 2 ? $"🏆 {engine.Team2Name.ToUpperInvariant()} WINS ({topScore} PTS)!"
                : "🤝 TIE GAME!";
        }
        else
        {
            WinnerText = string.Empty;
        }

        if (engine.CurrentSurvey == null)
        {
            IsSuddenDeathRound = false;
            IsNormalRound = true;
            IsSuddenDeathRevealed = false;
            QuestionText = "WELCOME TO FAMILY FEUD!";
            CategoryText = $"{VenueName} • Hosted by {HostName} • FIRST TO {FeudGameEngine.WinningScore} POINTS WINS!";
            foreach (var s in LeftSlots.Concat(RightSlots))
            {
                s.HasAnswer = false;
                s.AnswerText = string.Empty;
                s.Points = 0;
                s.IsRevealed = false;
            }
            return;
        }

        IsSuddenDeathRound = engine.CurrentSurvey.IsSuddenDeath;
        IsNormalRound = !IsSuddenDeathRound;
        QuestionText = engine.CurrentSurvey.Question;
        CategoryText = IsSuddenDeathRound
            ? "⚡ SUDDEN DEATH TIE-BREAKER • TOP #1 ANSWER ONLY (3x) ⚡"
            : $"ROUND {engine.RoundNumber} • {engine.CurrentSurvey.Category.ToUpperInvariant()}"
              + (engine.Phase == FeudGamePhase.StealAttempt ? " • 🎯 STEAL CHANCE!" : string.Empty);

        var topAns = engine.CurrentSurvey.Answers.FirstOrDefault();
        SuddenDeathAnswerText = topAns?.AnswerText.ToUpperInvariant() ?? string.Empty;
        SuddenDeathPoints = topAns?.Points ?? 0;
        IsSuddenDeathRevealed = topAns?.IsRevealed == true;

        var allSlots = LeftSlots.Concat(RightSlots).ToList();
        for (int i = 0; i < allSlots.Count; i++)
        {
            var slot = allSlots[i];
            var ans = engine.CurrentSurvey.Answers.FirstOrDefault(a => a.Rank == i + 1);
            if (ans != null)
            {
                slot.HasAnswer = true;
                slot.AnswerText = ans.AnswerText.ToUpperInvariant();
                slot.Points = ans.Points;
                slot.IsRevealed = ans.IsRevealed;
            }
            else
            {
                slot.HasAnswer = false;
                slot.AnswerText = string.Empty;
                slot.Points = 0;
                slot.IsRevealed = false;
            }
        }
    }

    public void FlashStrikeOverlay(int strikeCount)
    {
        StrikeOverlayText = strikeCount switch
        {
            1 => "❌",
            2 => "❌ ❌",
            _ => "❌ ❌ ❌"
        };
        IsStrikeOverlayVisible = true;

        _strikeTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1400) };
        _strikeTimer.Tick -= OnStrikeTimerTick;
        _strikeTimer.Tick += OnStrikeTimerTick;
        _strikeTimer.Stop();
        _strikeTimer.Start();
    }

    private void OnStrikeTimerTick(object? sender, EventArgs e)
    {
        _strikeTimer?.Stop();
        IsStrikeOverlayVisible = false;
    }
}
