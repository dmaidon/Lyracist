// Edited on Dec 15, 2026 @ 07:30:40 -> Capture return value of Assert.Single directly (xUnit2033)
using System.IO;
using PubBingo.Models;
using PubBingo.Services;
using PubBingo.ViewModels;

namespace PubBingo.Tests;

public sealed class PubBingoTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public PubBingoTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"PubBingoTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "pubbingo_test.db");
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_tempDir, recursive: true); } catch { }
    }

    private sealed class SilentSoundService : IBingoSoundService
    {
        public bool IsEnabled { get; set; } = true;
        public double Volume { get; set; } = 0.8;
        public void Warmup() { }
        public void PlayBallRollTick() { }
        public void PlayBallPop() { }
        public void PlayBingoClaimAlert() { }
        public void PlayFalseAlarmBuzzer() { }
        public void PlayWinnerFanfare() { }
        public void PlayNewGameChime() { }
        public void PlayNearWinAlert() { }
        public void StopAll() { }
        public void Dispose() { }
    }

    [Theory]
    [InlineData(1, BingoLetter.B, "B-1")]
    [InlineData(15, BingoLetter.B, "B-15")]
    [InlineData(16, BingoLetter.I, "I-16")]
    [InlineData(30, BingoLetter.I, "I-30")]
    [InlineData(31, BingoLetter.N, "N-31")]
    [InlineData(45, BingoLetter.N, "N-45")]
    [InlineData(46, BingoLetter.G, "G-46")]
    [InlineData(60, BingoLetter.G, "G-60")]
    [InlineData(61, BingoLetter.O, "O-61")]
    [InlineData(75, BingoLetter.O, "O-75")]
    public void BingoBallHelper_MapsClassic1To75RangesCorrectly(int ball, BingoLetter expectedLetter, string expectedCall)
    {
        Assert.Equal(expectedLetter, BingoBallHelper.GetLetter(ball));
        Assert.Equal(expectedCall, BingoBallHelper.FormatCall(ball));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(76)]
    public void BingoBallHelper_ThrowsOutOfRange(int invalidBall)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BingoBallHelper.GetLetter(invalidBall));
    }

    [Fact]
    public void SelectNextNumber_DrawsAll75UniqueNumbersWithoutDuplicates()
    {
        var engine = new BingoGameEngine();
        var drawn = new List<int>();

        for (int i = 0; i < 75; i++)
        {
            int? ball = engine.SelectNextNumber();
            Assert.NotNull(ball);
            Assert.InRange(ball.Value, 1, 75);
            drawn.Add(ball.Value);
        }

        Assert.Equal(75, drawn.Distinct().Count());
        Assert.Equal(75, engine.CalledCount);
        Assert.Equal(0, engine.RemainingCount);
        Assert.False(engine.CanSelectNextBall);
        Assert.Null(engine.SelectNextNumber());
    }

    [Fact]
    public void BuiltInPatterns_IncludeStandardFourCornersZDiagonalAndBlackout()
    {
        var patterns = BingoPatternCatalog.GetBuiltInPatterns();
        Assert.True(patterns.Count >= 16);

        var standard = patterns.Single(p => p.Key == "standard");
        Assert.True(standard.IsAnyLinePattern);

        var corners = patterns.Single(p => p.Key == "four_corners");
        Assert.Equal(4, corners.RequiredMarkedSquares);
        Assert.True(corners.Cells[0] && corners.Cells[4] && corners.Cells[20] && corners.Cells[24]);
        Assert.False(corners.Cells[12]);

        var zDiag = patterns.Single(p => p.Key == "z_diagonal");
        // Top row (5) + Bottom row (5) + interior anti-diagonal (row1 col3=8, row2 col2=12, row3 col1=16) = 13 squares
        Assert.Equal(13, zDiag.RequiredMarkedSquares);
        Assert.True(zDiag.Cells[4] && zDiag.Cells[8] && zDiag.Cells[12] && zDiag.Cells[16] && zDiag.Cells[20]);

        var blackout = patterns.Single(p => p.Key == "blackout");
        Assert.Equal(25, blackout.RequiredMarkedSquares);
    }

    [Fact]
    public void Engine_HoldClaimFalseAlarmConfirmWinnerAndUndo_WorkLosslessly()
    {
        var engine = new BingoGameEngine();
        Assert.True(engine.CallSpecificNumber(7));
        Assert.True(engine.CallSpecificNumber(22));
        Assert.True(engine.CallSpecificNumber(68));
        Assert.False(engine.CallSpecificNumber(22)); // duplicate blocked

        var checkValid = engine.VerifyNumbers([7, 22, 68]);
        Assert.True(checkValid.IsAllValid);
        Assert.Empty(checkValid.UncalledNumbers);

        var checkInvalid = engine.VerifyNumbers([7, 22, 44]);
        Assert.False(checkInvalid.IsAllValid);
        Assert.Equal([44], checkInvalid.UncalledNumbers);

        engine.HoldForBingoClaim();
        Assert.True(engine.IsBingoClaimed);
        Assert.False(engine.CanSelectNextBall);

        engine.FalseAlarmResumeGame();
        Assert.False(engine.IsBingoClaimed);
        Assert.True(engine.CanSelectNextBall);

        engine.ConfirmWinner("Sharon Roberts");
        Assert.True(engine.IsGameOver);
        Assert.Equal("Sharon Roberts", engine.WinnerName);

        Assert.True(engine.Undo());
        Assert.False(engine.IsGameOver);
        Assert.Equal(3, engine.CalledCount);
    }

    [Fact]
    public void Database_PersistsSettingsCustomPatternsAndHistory_AndHostViewModelIntegrates()
    {
        var db = new PubBingoDatabaseService(_dbPath);
        db.Initialize();

        var settings = db.LoadSettings();
        settings.VenueName = "Mulligan's Pub";
        settings.AnimateBallRoll = false;
        db.SaveSettings(settings);

        var reloadedSettings = db.LoadSettings();
        Assert.Equal("Mulligan's Pub", reloadedSettings.VenueName);
        Assert.False(reloadedSettings.AnimateBallRoll);

        var custom = new BingoPatternDefinition
        {
            Name = "Mulligan Mug",
            Category = "Custom",
            ShortRule = "Custom mug shape",
            Cells = Enumerable.Range(0, 25).Select(i => i % 2 == 0).ToArray()
        };
        db.SaveCustomPattern(custom);
        Assert.Contains(db.GetAllPatterns(), p => p.Name == "Mulligan Mug" && !p.IsBuiltIn);

        var engine = new BingoGameEngine();
        var sound = new SilentSoundService();
        var audienceVm = new AudienceDisplayViewModel();
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, reloadedSettings, _ => { }, () => { });

        // Switch pattern to Z-Diagonal
        var zPattern = hostVm.AvailablePatterns.Single(p => p.Key == "z_diagonal");
        hostVm.SelectedPattern = zPattern;
        Assert.Equal("Z-Diagonal (Letter Z)", audienceVm.PatternName);

        // Select 3 numbers via SelectNumberCommand (AnimateBallRoll is false so synchronous)
        hostVm.SelectNumberCommand.Execute(null);
        hostVm.SelectNumberCommand.Execute(null);
        hostVm.SelectNumberCommand.Execute(null);
        Assert.Equal(3, hostVm.CalledCount);
        Assert.Equal(3, audienceVm.CalledCount);
        Assert.Equal(2, audienceVm.RecentCalls.Count);

        // Verify input string parsing (supports letter-prefixed calls)
        int firstCalled = engine.CalledNumbers[0];
        hostVm.VerifyNumbersInput = $"{BingoBallHelper.FormatCall(firstCalled)}";
        Assert.StartsWith("✅ ALL 1 NUMBERS VERIFIED", hostVm.VerificationResultText);

        // Confirm winner & verify history saved + Undo removes history record
        hostVm.WinnerNameInput = "bar mike gilmore";
        hostVm.ConfirmBingoWinnerCommand.Execute(null);
        Assert.True(hostVm.IsGameOver);
        var savedRecord = Assert.Single(db.GetGameHistory());
        Assert.Equal("Bar Mike Gilmore", savedRecord.WinnerName);

        hostVm.UndoLastActionCommand.Execute(null);
        Assert.False(hostVm.IsGameOver);
        Assert.Empty(db.GetGameHistory());
    }

    [Fact]
    public void Engine_UndoDoesNotRevertPatternOrPrize()
    {
        var engine = new BingoGameEngine();
        engine.CallSpecificNumber(5);
        engine.SetPattern(BingoPatternCatalog.GetByKeyOrDefault("blackout"));
        engine.PrizeText = "Free Pizza";
        Assert.True(engine.Undo());
        Assert.Equal("blackout", engine.CurrentPattern.Key);
        Assert.Equal("Free Pizza", engine.PrizeText);
    }

    [Fact]
    public void Engine_StartNewGame_ClearsUndoHistory()
    {
        var engine = new BingoGameEngine();
        engine.CallSpecificNumber(5);
        engine.StartNewGame(incrementGameNumber: true);
        Assert.False(engine.CanUndo);
    }

    [Fact]
    public void Verifier_RejectsUnreadableTokens_ButAcceptsLetterPrefixedCalls()
    {
        var db = new PubBingoDatabaseService(_dbPath);
        db.Initialize();
        var engine = new BingoGameEngine();
        var hostVm = new GameHostViewModel(engine, db, new SilentSoundService(), new AudienceDisplayViewModel(), db.LoadSettings(), _ => { }, () => { });
        engine.CallSpecificNumber(4);
        hostVm.VerifyNumbersInput = "4 abc";
        Assert.StartsWith("⚠️ Can't read", hostVm.VerificationResultText);
        hostVm.VerifyNumbersInput = "B-4";
        Assert.StartsWith("✅", hostVm.VerificationResultText);
    }
}
