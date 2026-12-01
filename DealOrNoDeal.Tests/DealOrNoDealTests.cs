// Created on Nov 30, 2026 @ 23:36:00 -> Comprehensive unit tests for SQLite persistence, Banker AI, game flow, undo stack, proveout, and lossless save/resume
using System.IO;
using System.Linq;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using DealOrNoDeal.ViewModels;

namespace DealOrNoDeal.Tests;

public sealed class DealOrNoDealTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public DealOrNoDealTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"DealOrNoDealTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "test_dealornodeal.db");
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore transient file lock in temp dir
        }
    }

    [Fact]
    public void Database_InitializesAndSeedsBuiltInPresets_AndPersistsCustomDollarAmounts()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();

        var presets = db.GetAllPresets();
        Assert.True(presets.Count >= 4);
        Assert.Contains(presets, p => p.IsDefault && p.CaseCount == 26);

        var custom = new PrizeBoardPreset
        {
            Name = "Friday Bar Tab Night",
            Description = "Custom 12-case pub board",
            CurrencySymbol = "$",
            IsDefault = true,
            Slots =
            [
                new PrizeSlotDefinition { Amount = 1m, CustomLabel = "High Five" },
                new PrizeSlotDefinition { Amount = 5m, CustomLabel = "Domestic Draft" },
                new PrizeSlotDefinition { Amount = 10m },
                new PrizeSlotDefinition { Amount = 15m },
                new PrizeSlotDefinition { Amount = 20m },
                new PrizeSlotDefinition { Amount = 25m },
                new PrizeSlotDefinition { Amount = 35m },
                new PrizeSlotDefinition { Amount = 50m },
                new PrizeSlotDefinition { Amount = 75m },
                new PrizeSlotDefinition { Amount = 100m },
                new PrizeSlotDefinition { Amount = 150m },
                new PrizeSlotDefinition { Amount = 250m, CustomLabel = "Grand Bar Tab" }
            ]
        };

        long savedId = db.SavePreset(custom);
        Assert.True(savedId > 0);

        // Re-open database service to prove persistence from game to game / across restarts
        var dbReloaded = new DealDatabaseService(_dbPath);
        var active = dbReloaded.GetActiveDefaultPreset();
        Assert.Equal(savedId, active.Id);
        Assert.Equal("Friday Bar Tab Night", active.Name);
        Assert.Equal(12, active.CaseCount);
        Assert.Equal(250m, active.TopPrize);
        Assert.Equal("Grand Bar Tab", active.Slots.Last().CustomLabel);
    }

    [Fact]
    public void Database_SavesResumesAndTracksCompletedGamesWithStatsAndCsv()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();

        var preset = db.GetAllPresets().First(p => p.CaseCount == 16);
        var engine = new DealGameEngine();
        engine.StartNewGame(preset, "Sarah Connor", "DJ Dennis", "The Vault Pub");
        Assert.True(engine.SelectContestantCase(7));
        Assert.True(engine.InteractWithCase(1, suspenseMode: false));
        Assert.True(engine.InteractWithCase(2, suspenseMode: false));

        // Save mid-game
        var inProgressRecord = engine.BuildSavedGameRecord("Sarah Mid-Game Save");
        long gameId = db.SaveGame(inProgressRecord);
        engine.SavedGameId = gameId;

        var loaded = db.GetSavedGameById(gameId);
        Assert.NotNull(loaded);
        Assert.True(loaded!.IsInProgress);
        Assert.Equal(7, loaded.ContestantCaseNumber);
        Assert.Equal(2, loaded.CasesOpenedCount);

        // Resume into a brand-new engine instance
        var resumedEngine = new DealGameEngine();
        var snap = DealGameEngine.DeserializeSnapshot(loaded.SnapshotJson);
        Assert.NotNull(snap);
        resumedEngine.RestoreFromSnapshot(snap!);

        Assert.Equal(7, resumedEngine.ContestantCaseNumber);
        Assert.Equal(2, resumedEngine.OpenedCasesCount);
        Assert.Equal(GamePhase.OpenCases, resumedEngine.Phase);

        // Trigger immediate Banker call, present offer, accept DEAL
        Assert.True(resumedEngine.TriggerBankerCallNow());
        Assert.True(resumedEngine.PresentBankerOffer(customOfferAmount: 225m, customMessage: "Take the cash!"));
        Assert.True(resumedEngine.AcceptDeal());

        var completedRecord = resumedEngine.BuildSavedGameRecord("Sarah Finished");
        db.SaveGame(completedRecord);

        var stats = db.GetHistoryStats();
        Assert.Equal(1, stats.TotalCompletedGames);
        Assert.Equal(1, stats.DealsTaken);
        Assert.Equal(225m, stats.BiggestPayout);

        string csv = db.ExportHistoryToCsv(db.GetSavedGames());
        Assert.Contains("Sarah Connor", csv);
        Assert.Contains("225", csv);
    }

    [Fact]
    public void BankerEngine_RespectsPersonalitiesAndRemainsWithinBounds()
    {
        decimal[] board = [1m, 5m, 10m, 50m, 100m, 500m, 1000m, 5000m, 25000m, 100000m];

        var stingy = BankerEngine.CalculateOffer(board, 26, 4, BankerPersonality.Stingy);
        var classic = BankerEngine.CalculateOffer(board, 26, 4, BankerPersonality.Classic);
        var generous = BankerEngine.CalculateOffer(board, 26, 4, BankerPersonality.Generous);

        Assert.True(stingy.SuggestedOffer <= classic.SuggestedOffer);
        Assert.True(classic.SuggestedOffer <= generous.SuggestedOffer);
        Assert.InRange(classic.SuggestedOffer, board.Min(), board.Max());
        Assert.Equal(Math.Round(board.Average(), 2), classic.ExpectedValue);
    }

    [Fact]
    public void GameEngine_FullPlaythroughToFinalTwoSwapAndUndoWorks()
    {
        var preset = PrizeBoardPreset.CreateBuiltInPresets().First(p => p.CaseCount == 16);
        var engine = new DealGameEngine();
        engine.StartNewGame(preset, "Alex", "Guest DJ", "Lounge");

        // Pre-start manual swap
        decimal before1 = engine.Cases.First(c => c.CaseNumber == 1).Amount;
        decimal before2 = engine.Cases.First(c => c.CaseNumber == 2).Amount;
        Assert.True(engine.SwapCaseAssignmentsBeforeStart(1, 2));
        Assert.Equal(before2, engine.Cases.First(c => c.CaseNumber == 1).Amount);
        Assert.Equal(before1, engine.Cases.First(c => c.CaseNumber == 2).Amount);

        // Select contestant case #1
        Assert.True(engine.SelectContestantCase(1));
        Assert.Equal(GamePhase.OpenCases, engine.Phase);

        // Test Suspense Mode stage -> cancel -> stage -> reveal -> undo
        Assert.True(engine.InteractWithCase(2, suspenseMode: true));
        Assert.Equal(GamePhase.CaseStaged, engine.Phase);
        Assert.Equal(2, engine.StagedCaseNumber);
        Assert.True(engine.CancelStagedCase());
        Assert.Equal(GamePhase.OpenCases, engine.Phase);

        Assert.True(engine.InteractWithCase(2, suspenseMode: true));
        Assert.True(engine.RevealStagedCase());
        Assert.True(engine.Cases.First(c => c.CaseNumber == 2).IsOpened);

        Assert.True(engine.Undo());
        Assert.False(engine.Cases.First(c => c.CaseNumber == 2).IsOpened);

        // Play all the way down to Final Two by rejecting every Banker offer
        int safety = 0;
        while (engine.Phase != GamePhase.FinalTwoDecision && safety++ < 100)
        {
            if (engine.Phase == GamePhase.CaseStaged)
            {
                engine.RevealStagedCase();
            }
            else if (engine.Phase == GamePhase.OpenCases)
            {
                var nextCase = engine.Cases.First(c => !c.IsOpened && !c.IsContestantCase);
                engine.InteractWithCase(nextCase.CaseNumber, suspenseMode: false);
            }
            else if (engine.Phase == GamePhase.BankerCalling)
            {
                engine.PresentBankerOffer();
            }
            else if (engine.Phase == GamePhase.BankerOffer)
            {
                engine.RejectDeal(allowSwapAtFinalTwo: true);
            }
        }

        Assert.Equal(GamePhase.FinalTwoDecision, engine.Phase);
        Assert.Equal(2, engine.UnopenedCasesCount);

        var otherCase = engine.FinalOtherCase;
        Assert.NotNull(otherCase);
        decimal expectedWin = otherCase!.Amount;

        // Swap to the other remaining case
        Assert.True(engine.ResolveFinalTwo(swapCase: true));
        Assert.Equal(GamePhase.GameOver, engine.Phase);
        Assert.Equal(GameOutcome.NoDealSwappedCase, engine.Outcome);
        Assert.Equal(expectedWin, engine.FinalPayout);
    }

    [Fact]
    public void GameEngine_DealAccepted_CanRunProveoutAndSyncAudiencePayloadWithoutLeakingUnopenedValues()
    {
        var preset = PrizeBoardPreset.CreateBuiltInPresets().First(p => p.CaseCount == 16);
        var engine = new DealGameEngine();
        engine.StartNewGame(preset, "Jordan", "Guest DJ", "Pub");
        engine.SelectContestantCase(3);

        // Sync audience payload while unopened cases exist
        var audienceVm = new AudienceDisplayViewModel();
        audienceVm.SyncFromEngine(engine, new DealSettings(), AudienceSceneMode.Auto);
        var payload = audienceVm.ToBroadcastPayload();
        Assert.All(payload.Cases.Where(c => !c.IsOpened), c => Assert.Equal(string.Empty, c.OpenedDisplay));

        // Deal early
        Assert.True(engine.TriggerBankerCallNow());
        Assert.True(engine.PresentBankerOffer(150m));
        Assert.True(engine.AcceptDeal());
        Assert.Equal(GameOutcome.DealAccepted, engine.Outcome);
        Assert.Equal(150m, engine.FinalPayout);

        // Start Proveout and open remaining cases
        Assert.True(engine.StartProveout());
        Assert.Equal(GamePhase.Proveout, engine.Phase);
        var anyBoardCase = engine.Cases.First(c => !c.IsOpened && !c.IsContestantCase);
        Assert.True(engine.InteractWithCase(anyBoardCase.CaseNumber, suspenseMode: false));
        Assert.True(engine.RevealContestantCaseNow());
        Assert.True(engine.ContestantCase!.IsOpened);

        string cheatSheet = engine.GenerateCaseCheatSheet();
        Assert.Contains("Case # 3", cheatSheet);
    }
}
