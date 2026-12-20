// Edited on Dec 20, 2026 @ 11:09:00 -> Add mobile player QR code & join URL properties for Audience Display
using System.Collections.ObjectModel;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using PubBingo.Models;
using PubBingo.Services;

namespace PubBingo.ViewModels;

public partial class AudienceDisplayViewModel : ObservableObject
{
    public ObservableCollection<MasterBoardBallItem> BallsB { get; } = [];
    public ObservableCollection<MasterBoardBallItem> BallsI { get; } = [];
    public ObservableCollection<MasterBoardBallItem> BallsN { get; } = [];
    public ObservableCollection<MasterBoardBallItem> BallsG { get; } = [];
    public ObservableCollection<MasterBoardBallItem> BallsO { get; } = [];
    public ObservableCollection<PatternCellItem> PatternCells { get; } = [];
    public ObservableCollection<RecentCallChip> RecentCalls { get; } = [];

    private readonly Dictionary<int, MasterBoardBallItem> _ballByNumber = [];

    [ObservableProperty] private string _venueName = "Live Pub Bingo Night";
    [ObservableProperty] private string _hostName = "DJ Host";
    [ObservableProperty] private int _gameNumber = 1;
    [ObservableProperty] private string _patternName = "Standard Bingo (Any Line)";
    [ObservableProperty] private string _patternRule = "Any 5 in a row — Horizontal, Vertical, or Diagonal";
    [ObservableProperty] private string _prizeText = "$25 Bar Tab";
    [ObservableProperty] private string _freeSpaceBadge = "★ FREE SPACE IS WILD";

    [ObservableProperty] private bool _hasCurrentBall;
    [ObservableProperty] private bool _isRolling;
    [ObservableProperty] private string _currentBallLetter = "BINGO";
    [ObservableProperty] private string _currentBallNumberText = "READY";
    [ObservableProperty] private string _currentBallCallCode = "WAITING FOR FIRST BALL";
    [ObservableProperty] private string _currentBallAccentHex = "#F59E0B";

    [ObservableProperty] private int _calledCount;
    [ObservableProperty] private int _remainingCount = 75;
    [ObservableProperty] private string _progressSummary = "0 / 75 CALLED  •  75 LEFT";

    [ObservableProperty] private bool _isBingoClaimed;
    [ObservableProperty] private bool _isGameOver;
    [ObservableProperty] private string _winnerName = string.Empty;
    [ObservableProperty] private string _winnerHeadline = string.Empty;

    [ObservableProperty] private string _nearWinText = string.Empty;
    [ObservableProperty] private bool _isMobileServerRunning;
    [ObservableProperty] private string _mobileJoinUrl = string.Empty;
    [ObservableProperty] private BitmapImage? _mobileQrCodeImage;

    public void SetMobileQrInfo(bool isRunning, string joinUrl, BitmapImage? qrCodeImage)
    {
        IsMobileServerRunning = isRunning;
        MobileJoinUrl = joinUrl;
        MobileQrCodeImage = qrCodeImage;
    }

    public AudienceDisplayViewModel()
    {
        BuildMasterBoard();
        BuildPatternCells();
    }

    private void BuildMasterBoard()
    {
        for (int n = 1; n <= 75; n++)
        {
            var item = new MasterBoardBallItem { Number = n };
            _ballByNumber[n] = item;
            switch (item.Letter)
            {
                case BingoLetter.B: BallsB.Add(item); break;
                case BingoLetter.I: BallsI.Add(item); break;
                case BingoLetter.N: BallsN.Add(item); break;
                case BingoLetter.G: BallsG.Add(item); break;
                case BingoLetter.O: BallsO.Add(item); break;
            }
        }
    }

    private void BuildPatternCells()
    {
        PatternCells.Clear();
        for (int r = 0; r < 5; r++)
        {
            for (int c = 0; c < 5; c++)
            {
                PatternCells.Add(new PatternCellItem { Row = r, Column = c });
            }
        }
    }

    public void ShowRollingBall(int previewNumber)
    {
        IsRolling = true;
        HasCurrentBall = true;
        CurrentBallLetter = BingoBallHelper.GetLetterString(previewNumber);
        CurrentBallNumberText = previewNumber.ToString();
        CurrentBallCallCode = "ROLLING...";
        CurrentBallAccentHex = BingoBallHelper.GetColumnAccentHex(previewNumber);
    }

    public void SyncFromEngine(BingoGameEngine engine, BingoSettings settings)
    {
        IsRolling = false;
        VenueName = string.IsNullOrWhiteSpace(settings.VenueName) ? "Live Pub Bingo Night" : settings.VenueName;
        HostName = string.IsNullOrWhiteSpace(settings.HostName) ? "DJ Host" : settings.HostName;
        GameNumber = engine.GameNumber;
        PatternName = engine.CurrentPattern.Name;
        PatternRule = engine.CurrentPattern.ShortRule;
        PrizeText = string.IsNullOrWhiteSpace(engine.PrizeText) ? "Bragging Rights" : engine.PrizeText;
        FreeSpaceBadge = engine.FreeSpaceWild && engine.CurrentPattern.FreeSpaceIncluded
            ? "★ CENTER FREE SPACE WILD"
            : "NO FREE SPACE REQUIRED";

        for (int i = 0; i < 25; i++)
        {
            bool active = i < engine.CurrentPattern.Cells.Length && engine.CurrentPattern.Cells[i];
            PatternCells[i].IsActive = active;
            PatternCells[i].IsFreeSpaceActive = PatternCells[i].IsCenterFree && engine.FreeSpaceWild;
        }

        int? current = engine.CurrentBall;
        for (int n = 1; n <= 75; n++)
        {
            var ball = _ballByNumber[n];
            bool called = engine.IsNumberCalled(n);
            ball.IsCalled = called;
            ball.IsCurrentCall = current.HasValue && current.Value == n;
            ball.CallOrder = called ? engine.GetCallOrder(n) : 0;
        }

        if (current.HasValue)
        {
            HasCurrentBall = true;
            CurrentBallLetter = BingoBallHelper.GetLetterString(current.Value);
            CurrentBallNumberText = current.Value.ToString();
            CurrentBallCallCode = $"BALL #{engine.CalledCount}  •  {BingoBallHelper.FormatCall(current.Value)}";
            CurrentBallAccentHex = BingoBallHelper.GetColumnAccentHex(current.Value);
        }
        else
        {
            HasCurrentBall = false;
            CurrentBallLetter = "BINGO";
            CurrentBallNumberText = "1-75";
            CurrentBallCallCode = "CARDS READY — FIRST BALL UP!";
            CurrentBallAccentHex = "#F59E0B";
        }

        CalledCount = engine.CalledCount;
        RemainingCount = engine.RemainingCount;
        ProgressSummary = $"{engine.CalledCount} / 75 CALLED  •  {engine.RemainingCount} REMAINING";

        RecentCalls.Clear();
        var calledList = engine.CalledNumbers;
        // Show up to 8 previous calls (excluding the active current ball) in reverse chronological order
        for (int idx = calledList.Count - 2; idx >= Math.Max(0, calledList.Count - 9); idx--)
        {
            RecentCalls.Add(new RecentCallChip
            {
                Number = calledList[idx],
                CallOrder = idx + 1
            });
        }

        IsBingoClaimed = engine.IsBingoClaimed;
        IsGameOver = engine.IsGameOver;
        WinnerName = engine.WinnerName;
        WinnerHeadline = engine.IsGameOver
            ? $"🏆 BINGO! {engine.WinnerName.ToUpperInvariant()} WINS {PrizeText.ToUpperInvariant()}!"
            : string.Empty;
    }
}
