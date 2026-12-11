// Edited on Dec 11, 2026 @ 08:21:00 -> Test Final Two two-step reveal (open contestant's choice first, hide leftover button until opened, then open leftover case)
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using DealOrNoDeal.ViewModels;
using Lyracist.Shared;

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
        Assert.True(presets.Count >= 5);
        Assert.Contains(presets, p => p.IsDefault && p.CaseCount == 26);
        Assert.Contains(presets, p => p.IsBuiltIn && p.TopPrize == 1000m && p.CaseCount == 26);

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

        // Delete the $1,000 built-in preset and re-run Initialize() to verify existing DBs receive newly added built-in presets without losing custom default
        var thousandPreset = dbReloaded.GetAllPresets().First(p => p.IsBuiltIn && p.TopPrize == 1000m);
        Assert.True(dbReloaded.DeletePreset(thousandPreset.Id));
        dbReloaded.Initialize();
        Assert.Contains(dbReloaded.GetAllPresets(), p => p.IsBuiltIn && p.TopPrize == 1000m);
        Assert.Equal("Friday Bar Tab Night", dbReloaded.GetActiveDefaultPreset().Name);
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

        // Swap to the other remaining case -> opens ONLY the contestant's chosen case first, leaving original case #1 sealed until opened next
        Assert.True(engine.ResolveFinalTwo(swapCase: true));
        Assert.Equal(GamePhase.GameOver, engine.Phase);
        Assert.Equal(GameOutcome.NoDealSwappedCase, engine.Outcome);
        Assert.Equal(expectedWin, engine.FinalPayout);
        Assert.True(otherCase.IsOpened);
        Assert.False(engine.ContestantCase!.IsOpened);
        Assert.Equal(1, engine.UnopenedCasesCount);

        // Now reveal the last remaining leftover case (#1)
        Assert.True(engine.RevealRemainingFinalCase());
        Assert.True(engine.ContestantCase.IsOpened);
        Assert.Equal(0, engine.UnopenedCasesCount);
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

    [Fact]
    public void GameEngine_SuspenseMode_SecondClickOnStagedCaseOpensIt_AndOtherCaseSwitchesSpotlight()
    {
        var preset = PrizeBoardPreset.CreateBuiltInPresets().First(p => p.CaseCount == 16);
        var engine = new DealGameEngine();
        engine.StartNewGame(preset, "Sam", "Guest DJ", "Pub");
        Assert.True(engine.SelectContestantCase(1));

        // 1st click on Case #13 stages it
        Assert.True(engine.InteractWithCase(13, suspenseMode: true));
        Assert.Equal(GamePhase.CaseStaged, engine.Phase);
        Assert.Equal(13, engine.StagedCaseNumber);
        Assert.False(engine.Cases.First(c => c.CaseNumber == 13).IsOpened);

        // Clicking another case (#7) moves spotlight to #7 instead of getting stuck
        Assert.True(engine.InteractWithCase(7, suspenseMode: true));
        Assert.Equal(GamePhase.CaseStaged, engine.Phase);
        Assert.Equal(7, engine.StagedCaseNumber);

        // Clicking #13 again stages #13, then clicking #13 a second time opens it immediately
        Assert.True(engine.InteractWithCase(13, suspenseMode: true));
        Assert.True(engine.InteractWithCase(13, suspenseMode: true));
        Assert.True(engine.Cases.First(c => c.CaseNumber == 13).IsOpened);
        Assert.Equal(13, engine.LastRevealedCaseNumber);
        Assert.NotEqual(GamePhase.CaseStaged, engine.Phase);
    }

    [Fact]
    public void GameHostViewModel_BlackoutAndSceneButtons_ToggleOffOnSecondClick()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new DealSoundService { IsEnabled = false };

        var vm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        // Clicking Blackout turns blackout ON
        vm.SetSceneModeCommand.Execute("Blackout");
        Assert.Equal(AudienceSceneMode.Blackout, vm.SelectedSceneOverride);
        Assert.True(vm.IsSceneBlackout);
        Assert.True(audienceVm.IsBlackoutVisible);

        // Clicking Blackout a second time restores previous scene (Auto)
        vm.SetSceneModeCommand.Execute("Blackout");
        Assert.Equal(AudienceSceneMode.Auto, vm.SelectedSceneOverride);
        Assert.False(vm.IsSceneBlackout);
        Assert.False(audienceVm.IsBlackoutVisible);

        // Clicking Title turns Title ON, Blackout turns Blackout ON, Blackout again restores Title, Title again returns to Auto
        vm.SetSceneModeCommand.Execute("TitleScreen");
        Assert.Equal(AudienceSceneMode.TitleScreen, vm.SelectedSceneOverride);
        vm.SetSceneModeCommand.Execute("Blackout");
        Assert.Equal(AudienceSceneMode.Blackout, vm.SelectedSceneOverride);
        vm.SetSceneModeCommand.Execute("Blackout");
        Assert.Equal(AudienceSceneMode.TitleScreen, vm.SelectedSceneOverride);
        vm.SetSceneModeCommand.Execute("TitleScreen");
        Assert.Equal(AudienceSceneMode.Auto, vm.SelectedSceneOverride);
    }

    [Fact]
    public void GameEngine_OpeningCase_TriggersAnimatedRevealPayloadAndCanBeSkipped()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new DealSoundService { IsEnabled = false };

        var vm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { })
        {
            ContestantName = "Jamie"
        };
        vm.StartNewGame();
        Assert.True(engine.SelectContestantCase(1));

        int beforeSeq = audienceVm.RevealSequenceId;
        Assert.True(engine.InteractWithCase(13, suspenseMode: false));

        Assert.True(audienceVm.IsRevealAnimationVisible);
        Assert.Equal(beforeSeq + 1, audienceVm.RevealSequenceId);
        Assert.Equal(13, audienceVm.RevealCaseNumber);
        Assert.False(string.IsNullOrWhiteSpace(audienceVm.RevealFormattedAmount));
        Assert.False(string.IsNullOrWhiteSpace(audienceVm.RevealMoodText));

        var payload = audienceVm.ToBroadcastPayload();
        Assert.True(payload.IsRevealAnimationVisible);
        Assert.Equal(13, payload.RevealCaseNumber);

        vm.SkipRevealAnimationCommand.Execute(null);
        Assert.False(audienceVm.IsRevealAnimationVisible);
    }

    [Fact]
    public void GameEngine_ProveoutMode_ShowsWhatIfBankerOffersBetweenRoundsAndComparesAgainstDeal()
    {
        var preset = PrizeBoardPreset.CreateBuiltInPresets().First(p => p.CaseCount == 16);
        var engine = new DealGameEngine();
        engine.StartNewGame(preset, "Taylor", "Guest DJ", "Lounge");
        Assert.True(engine.SelectContestantCase(4));

        // Take an early Deal for $120
        Assert.True(engine.TriggerBankerCallNow());
        Assert.True(engine.PresentBankerOffer(120m));
        Assert.True(engine.AcceptDeal());
        Assert.Equal(120m, engine.AcceptedDealAmount);

        // Start Proveout and open all cases in the proveout round until a "What If?" Banker Offer triggers
        Assert.True(engine.StartProveout());
        Assert.Equal(GamePhase.Proveout, engine.Phase);

        int picksNeeded = engine.CasesRemainingToOpenThisRound;
        Assert.True(picksNeeded > 0);

        for (int i = 0; i < picksNeeded; i++)
        {
            var next = engine.Cases.First(c => !c.IsOpened && !c.IsContestantCase);
            Assert.True(engine.InteractWithCase(next.CaseNumber, suspenseMode: false));
        }

        Assert.Equal(GamePhase.ProveoutOffer, engine.Phase);
        Assert.True(engine.CurrentBankerOffer.HasValue && engine.CurrentBankerOffer.Value > 0m);
        Assert.Contains(engine.OfferHistory, o => o.Decision == "WHAT IF");

        var audienceVm = new AudienceDisplayViewModel();
        audienceVm.SyncFromEngine(engine, new DealSettings(), AudienceSceneMode.Auto);
        Assert.True(audienceVm.IsProveoutOfferVisible);
        Assert.Contains("$120", audienceVm.ProveoutDealTakenText);
        Assert.False(string.IsNullOrWhiteSpace(audienceVm.ProveoutComparisonText));

        // Continue proveout cleanly
        Assert.True(engine.ContinueProveout());
        Assert.Equal(GamePhase.Proveout, engine.Phase);
    }

    [Theory]
    [InlineData("john mclamb", "John McLamb")]
    [InlineData("mclamb", "McLamb")]
    [InlineData("DeaR", "DeaR")]
    [InlineData("deaR", "DeaR")]
    [InlineData("sarah o'neal", "Sarah O'Neal")]
    [InlineData("DENNIS MAIDON", "Dennis Maidon")]
    public void ContestantName_CapitalizesProperlyAndPreservesMixedCaseAndPrefixes(string input, string expected)
    {
        var preset = PrizeBoardPreset.CreateBuiltInPresets().First(p => p.CaseCount == 16);
        var engine = new DealGameEngine();
        engine.StartNewGame(preset, input, "Guest DJ", "Pub");

        Assert.Equal(expected, engine.ContestantName);

        var audienceVm = new AudienceDisplayViewModel();
        audienceVm.SyncFromEngine(engine, new DealSettings(), AudienceSceneMode.Auto);
        Assert.Equal(expected, audienceVm.ContestantName);
        Assert.Contains(expected, audienceVm.ResultHeadline);
    }

    [Fact]
    public void Settings_RevealBackdropOpacity_PersistsAndPropagatesToAudienceAndWebCast()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();

        var settings = db.LoadSettings();
        Assert.Equal(0.55, settings.RevealBackdropOpacity, precision: 2);

        settings.RevealBackdropOpacity = 0.35;
        db.SaveSettings(settings);

        var reloaded = db.LoadSettings();
        Assert.Equal(0.35, reloaded.RevealBackdropOpacity, precision: 2);

        var engine = new DealGameEngine();
        engine.StartNewGame(db.GetActiveDefaultPreset(), "Chris", "Guest DJ", "Pub");
        var audienceVm = new AudienceDisplayViewModel();
        audienceVm.SyncFromEngine(engine, reloaded, AudienceSceneMode.Auto);

        Assert.Equal(0.35, audienceVm.RevealBackdropOpacity, precision: 2);
        Assert.Equal(0.35, audienceVm.ToBroadcastPayload().RevealBackdropOpacity, precision: 2);
    }

    [Fact]
    public void PowerFailureRecovery_SavesAtomicCheckpointOnEveryMoveAndRestoresExactStateAfterCrash()
    {
        string recoveryPath = Path.Combine(_tempDir, "dealornodeal_recovery.json");
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();

        // Session 1: play partway through a game, then simulate sudden power loss (no FlushOnCleanExit)
        var recovery1 = new GameRecoveryService(recoveryPath);
        var engine1 = new DealGameEngine();
        var audience1 = new AudienceDisplayViewModel();
        using var sound1 = new DealSoundService { IsEnabled = false };
        var host1 = new GameHostViewModel(engine1, db, sound1, audience1, settings, _ => { }, () => { }, recovery1);

        host1.ContestantName = "john mclamb";
        host1.StartNewGame();
        Assert.True(engine1.SelectContestantCase(9));
        Assert.True(engine1.InteractWithCase(2, suspenseMode: false));
        Assert.True(engine1.InteractWithCase(5, suspenseMode: false));
        Assert.True(engine1.TriggerBankerCallNow());
        Assert.True(engine1.PresentBankerOffer(350m, "Power-outage test offer"));

        decimal expectedBarrel9Amount = engine1.ContestantCase!.Amount;
        int expectedRound = engine1.CurrentRound;
        int expectedOpenedCount = engine1.OpenedCasesCount;

        // Session 2: brand-new process after power comes back on
        var recovery2 = new GameRecoveryService(recoveryPath);
        Assert.True(recovery2.HasPendingCheckpoint());
        var cp = recovery2.TryLoadCheckpoint();
        Assert.NotNull(cp);
        Assert.False(cp!.WasCleanExit);
        Assert.Equal("John McLamb", cp.Snapshot.ContestantName);

        var engine2 = new DealGameEngine();
        var audience2 = new AudienceDisplayViewModel();
        using var sound2 = new DealSoundService { IsEnabled = false };
        var host2 = new GameHostViewModel(engine2, db, sound2, audience2, settings, _ => { }, () => { }, recovery2);

        host2.RestoreFromRecoveryCheckpoint(cp);

        Assert.Equal("John McLamb", engine2.ContestantName);
        Assert.Equal(9, engine2.ContestantCaseNumber);
        Assert.Equal(expectedBarrel9Amount, engine2.ContestantCase!.Amount);
        Assert.Equal(expectedRound, engine2.CurrentRound);
        Assert.Equal(expectedOpenedCount, engine2.OpenedCasesCount);
        Assert.Equal(GamePhase.BankerOffer, engine2.Phase);
        Assert.Equal(350m, engine2.CurrentBankerOffer);

        // Accepting the Deal finishes the game and clears the pending crash-recovery checkpoint
        Assert.True(engine2.AcceptDeal());
        Assert.False(recovery2.HasPendingCheckpoint());
    }

    [Fact]
    public void PreGameBanner_PersistsSettings_UpdatesTopPrizeWithSelectedPreset_AndRespectsVisibilityToggles()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();

        var settings = db.LoadSettings();
        settings.HostName = "DJ Dennis & Sarah";
        settings.VenueName = "The Barrel Room";
        settings.ShowPreGameBanner = true;
        settings.PreGameEditionBadge = "🥃 KENTUCKY BOURBON BARREL EDITION";
        settings.PreGameTopPrizeLabel = "GRAND PRIZE UP TO";
        settings.PreGamePromoMessage = "Grab a ticket at the DJ booth!";
        settings.ShowPreGameVenue = true;
        settings.ShowPreGameHosts = true;
        settings.ShowPreGameTopPrize = true;
        db.SaveSettings(settings);

        var reloaded = db.LoadSettings();
        Assert.Equal("DJ Dennis & Sarah", reloaded.HostName);
        Assert.Equal("The Barrel Room", reloaded.VenueName);
        Assert.Equal("🥃 KENTUCKY BOURBON BARREL EDITION", reloaded.PreGameEditionBadge);
        Assert.Equal("GRAND PRIZE UP TO", reloaded.PreGameTopPrizeLabel);
        Assert.Equal("Grab a ticket at the DJ booth!", reloaded.PreGamePromoMessage);

        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new DealSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, reloaded, _ => { }, () => { });

        // In Ready phase, Audience Display shows Pre-Game Banner with Host(s), Venue, and Top Prize of active preset
        Assert.True(audienceVm.IsTitleScreenVisible);
        Assert.Equal("LIVE AT THE BARREL ROOM", audienceVm.PreGameVenueLine);
        Assert.Equal("HOSTED BY  DJ Dennis & Sarah", audienceVm.PreGameHostLine);
        Assert.Equal("GRAND PRIZE UP TO", audienceVm.PreGameTopPrizeLabel);
        Assert.Equal("$1,000,000", audienceVm.PreGameTopPrizeFormatted);
        Assert.True(audienceVm.ShowPreGameVenueLine);
        Assert.True(audienceVm.ShowPreGameHostLine);
        Assert.True(audienceVm.ShowPreGameTopPrizeBlock);
        Assert.True(audienceVm.ShowPreGamePromoLine);

        // Switching selected preset on Host Console updates the Audience Pre-Game Top Prize immediately
        var pubPreset = hostVm.AvailablePresets.First(p => p.TopPrize == 100m);
        hostVm.SelectedPreset = pubPreset;
        Assert.Equal("$100", audienceVm.PreGameTopPrizeFormatted);

        // Changing Venue Name in Settings after engine already has a venue updates Pre-Game Banner immediately
        engine.VenueName = "The Barrel Room";
        reloaded.VenueName = "Kentucky Oak Tavern";
        hostVm.ApplySettings(reloaded);
        Assert.Equal("Kentucky Oak Tavern", audienceVm.VenueName);
        Assert.Equal("LIVE AT KENTUCKY OAK TAVERN", audienceVm.PreGameVenueLine);

        var payload = audienceVm.ToBroadcastPayload();
        Assert.Equal("TitleScreen", payload.EffectiveScene);
        Assert.Equal("LIVE AT KENTUCKY OAK TAVERN", payload.PreGameVenueLine);
        Assert.Equal("HOSTED BY  DJ Dennis & Sarah", payload.PreGameHostLine);
        Assert.Equal("$100", payload.PreGameTopPrizeFormatted);
        Assert.Equal("Grab a ticket at the DJ booth!", payload.PreGamePromoMessage);

        // Disabling individual fields hides them in Audience VM and omits them from WebCast payload
        reloaded.ShowPreGameVenue = false;
        reloaded.ShowPreGameHosts = false;
        reloaded.ShowPreGameTopPrize = false;
        reloaded.ShowPreGameBanner = false;
        audienceVm.SyncFromEngine(engine, reloaded, AudienceSceneMode.Auto, pubPreset);

        Assert.False(audienceVm.IsTitleScreenVisible);
        Assert.Equal(AudienceSceneMode.GameBoard, audienceVm.EffectiveScene);
        Assert.False(audienceVm.ShowPreGameVenueLine);
        Assert.False(audienceVm.ShowPreGameHostLine);
        Assert.False(audienceVm.ShowPreGameTopPrizeBlock);

        var hiddenPayload = audienceVm.ToBroadcastPayload();
        Assert.Equal(string.Empty, hiddenPayload.PreGameVenueLine);
        Assert.Equal(string.Empty, hiddenPayload.PreGameHostLine);
        Assert.Equal(string.Empty, hiddenPayload.PreGameTopPrizeFormatted);
    }

    [Fact]
    public void AboutViewModel_ShowsFullFourPartVersionAndPackageVersion()
    {
        var about = new AboutViewModel();
        Assert.Contains("Version ", about.VersionText);
        Assert.Contains("Package Version ", about.VersionText);

        // Extract the build version segment before the bullet and verify it has all 4 dot-separated parts
        string buildPart = about.VersionText.Split('•')[0].Replace("Version ", string.Empty).Trim();
        Assert.Equal(4, buildPart.Split('.').Length);
    }

    [Theory]
    [InlineData("1.0.0", "1.0.1", true)]
    [InlineData("1.0.1", "1.1.0", true)]
    [InlineData("1.2.0", "1.10.0", true)]
    [InlineData("v1.0.1+abc123", "v1.0.2", true)]
    [InlineData("1.0.1", "1.0.1", false)]
    [InlineData("1.0.2", "1.0.1", false)]
    [InlineData("2.0.0", "1.9.9", false)]
    public void AppUpdateService_IsNewerVersion_ComparesPackageVersionsAccurately(string current, string remote, bool expectedNewer)
    {
        Assert.Equal(expectedNewer, AppUpdateService.IsNewerVersion(current, remote));
    }

    [Fact]
    public void AppUpdateService_ManifestParsing_Sha256Verification_AndSettingsPersistenceWork()
    {
        string sampleJson = """
            {
              "version": "1.0.2",
              "buildVersion": "26.12.3.30",
              "downloadUrl": "https://maidonww.com/downloads/DealOrNoDeal_Setup-1.0.2.exe",
              "sha256": "deadbeef",
              "releaseNotes": "• Added website updater",
              "publishedUtc": "2026-12-03T16:30:00Z"
            }
            """;

        Assert.True(AppUpdateService.TryParseManifest(sampleJson, out var manifest, out string err));
        Assert.NotNull(manifest);
        Assert.Equal(string.Empty, err);
        Assert.Equal("1.0.2", manifest!.Version);
        Assert.Equal("26.12.3.30", manifest.BuildVersion);

        // Reject manifest missing valid URL
        Assert.False(AppUpdateService.TryParseManifest("{\"version\":\"1.0.2\",\"downloadUrl\":\"not-a-url\"}", out _, out _));

        // Verify SHA-256 helper passes on exact match and rejects mismatch
        string sampleFile = Path.Combine(_tempDir, "sample_installer.bin");
        File.WriteAllText(sampleFile, "DealOrNoDeal-Setup-Payload");
        string realHash = AppUpdateService.ComputeFileSha256(sampleFile);
        Assert.True(AppUpdateService.VerifyFileSha256(sampleFile, realHash, out _));
        Assert.False(AppUpdateService.VerifyFileSha256(sampleFile, "00000000000000000000000000000000", out _));

        // Verify SQLite DealSettings persists update preferences
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        Assert.True(settings.AutoCheckForUpdates);
        Assert.Equal(AppUpdateService.DefaultDealOrNoDealManifestUrl, settings.UpdateManifestUrl);

        settings.AutoCheckForUpdates = false;
        settings.SkippedUpdateVersion = "1.0.2";
        settings.UpdateManifestUrl = "https://maidonww.com/custom/dond-version.json";
        db.SaveSettings(settings);

        var reloaded = db.LoadSettings();
        Assert.False(reloaded.AutoCheckForUpdates);
        Assert.Equal("1.0.2", reloaded.SkippedUpdateVersion);
        Assert.Equal("https://maidonww.com/custom/dond-version.json", reloaded.UpdateManifestUrl);
    }

    [Fact]
    public async Task ContestantDraw_HostAndPhoneSignUps_HttpPortal_Shuffle_AndSendWinnerToGameWork()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        settings.VenueName = "Kentucky Oak Tavern";
        settings.HostName = "DJ Dennis";

        var audienceVm = new AudienceDisplayViewModel();
        string sentWinnerName = string.Empty;
        AudienceSceneMode lastScene = AudienceSceneMode.Auto;

        var drawVm = new ContestantDrawViewModel(
            db,
            displayManager: null,
            audienceVm,
            sound: null,
            settings,
            () => "$1,000",
            winner => sentWinnerName = winner,
            scene => lastScene = scene,
            _ => { });

        // 1. Manual + bulk host additions with proper-casing
        drawVm.ManualNameInput = "john mclamb";
        drawVm.AddApplicant();
        drawVm.BulkNamesInput = "sarah o'neal\nDeaR, alex carter";
        drawVm.AddBulkNames();

        Assert.Equal(4, drawVm.TotalCount);
        Assert.Equal(4, drawVm.EligibleCount);
        Assert.Contains(drawVm.Applicants, a => a.Name == "John McLamb" && a.Source == "Host");
        Assert.Contains(drawVm.Applicants, a => a.Name == "Sarah O'Neal");
        Assert.Contains(drawVm.Applicants, a => a.Name == "DeaR");

        // 2. Real HTTP test of mobile phone sign-up portal (/apply, /api/apply-info, POST /api/apply)
        int testPort = Random.Shared.Next(24000, 34000);
        using var server = new DealWebCastServer(() => audienceVm.ToBroadcastPayload());
        server.SetApplicantCallbacks(drawVm.BuildPortalInfo, drawVm.HandlePhoneSubmission);
        Assert.True(server.Start(testPort));

        var ct = TestContext.Current.CancellationToken;
        using var http = new HttpClient();
        string applyHtml = await http.GetStringAsync($"http://127.0.0.1:{testPort}/apply", ct);
        Assert.Contains("Enter Contestant Draw!", applyHtml);

        string infoJson = await http.GetStringAsync($"http://127.0.0.1:{testPort}/api/apply-info", ct);
        Assert.Contains("Kentucky Oak Tavern", infoJson);
        Assert.Contains("$1,000", infoJson);

        using var postBody1 = new StringContent("{\"name\":\"taylor swift\"}", Encoding.UTF8, "application/json");
        var postResp1 = await http.PostAsync($"http://127.0.0.1:{testPort}/api/apply", postBody1, ct);
        Assert.True(postResp1.IsSuccessStatusCode);
        var submit1 = JsonSerializer.Deserialize<ApplicantSubmitResult>(await postResp1.Content.ReadAsStringAsync(ct));
        Assert.NotNull(submit1);
        Assert.True(submit1!.Ok);
        Assert.False(submit1.AlreadyEntered);
        Assert.Equal("Taylor Swift", submit1.FormattedName);
        Assert.Equal(5, drawVm.EligibleCount);

        // Duplicate phone tap is deduplicated cleanly
        using var postBodyDup = new StringContent("{\"name\":\"TAYLOR SWIFT\"}", Encoding.UTF8, "application/json");
        var postRespDup = await http.PostAsync($"http://127.0.0.1:{testPort}/api/apply", postBodyDup, ct);
        var submitDup = JsonSerializer.Deserialize<ApplicantSubmitResult>(await postRespDup.Content.ReadAsStringAsync(ct));
        Assert.True(submitDup!.Ok);
        Assert.True(submitDup.AlreadyEntered);
        Assert.Equal(5, drawVm.TotalCount);

        // Closing registration blocks new phone entries
        drawVm.IsRegistrationOpen = false;
        using var postBodyClosed = new StringContent("{\"name\":\"Chris Pine\"}", Encoding.UTF8, "application/json");
        var postRespClosed = await http.PostAsync($"http://127.0.0.1:{testPort}/api/apply", postBodyClosed, ct);
        var submitClosed = JsonSerializer.Deserialize<ApplicantSubmitResult>(await postRespClosed.Content.ReadAsStringAsync(ct));
        Assert.False(submitClosed!.Ok);
        Assert.Equal(5, drawVm.TotalCount);

        server.Stop();

        // 3. Shuffle & draw winner, verify Audience VM updates, then Send Winner to Game
        drawVm.ShufflePool();
        var winner = drawVm.DrawWinnerImmediate();
        Assert.NotNull(winner);
        Assert.True(drawVm.HasWinner);
        Assert.True(audienceVm.IsDrawWinnerSelected);
        Assert.Equal(winner!.Name, audienceVm.DrawCurrentName);

        drawVm.SendWinnerToGame();
        Assert.Equal(winner.Name, sentWinnerName);
        Assert.Equal(AudienceSceneMode.Auto, lastScene);
        Assert.True(winner.HasWon);
        Assert.False(winner.IsEligible);
        Assert.Equal(4, drawVm.EligibleCount);

        // 4. Reload from SQLite to confirm persistence of all entries & drawn status
        var reloadedApplicants = db.GetApplicants();
        Assert.Equal(5, reloadedApplicants.Count);
        Assert.Single(reloadedApplicants, a => a.HasWon && a.Name == winner.Name);
    }

    [Fact]
    public void ContestantDraw_Populate25TestNames_And5To10SecondThinkingScheduleAndChaseLightsWork()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var audienceVm = new AudienceDisplayViewModel();
        var drawVm = new ContestantDrawViewModel(
            db,
            displayManager: null,
            audienceVm,
            sound: null,
            db.LoadSettings(),
            () => "$1,000",
            _ => { },
            _ => { },
            _ => { });

        // 1. Populate 25 random test applicants (and a 2nd click adds 25 more distinct names = 50)
        drawVm.PopulateTestApplicantsCommand.Execute(null);
        Assert.Equal(25, drawVm.TotalCount);
        Assert.Equal(25, drawVm.EligibleCount);
        Assert.Equal(25, drawVm.Applicants.Select(a => a.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        drawVm.PopulateTestApplicantsCommand.Execute(null);
        Assert.Equal(50, drawVm.TotalCount);

        // 2. Verify random thinking duration is strictly 5,000..10,000 ms and step schedule decelerates cleanly
        for (int i = 0; i < 30; i++)
        {
            int ms = ContestantDrawViewModel.PickRandomThinkingDurationMs();
            Assert.InRange(ms, 5000, 10000);
        }

        var delays5s = ContestantDrawViewModel.BuildThinkingStepDelays(5000);
        var delays10s = ContestantDrawViewModel.BuildThinkingStepDelays(10000);
        Assert.InRange(delays5s.Sum(), 4950, 5050);
        Assert.InRange(delays10s.Sum(), 9950, 10050);
        Assert.True(delays10s.Last() > delays10s.First() * 4);

        // 3. Verify Audience chase-light alternation, barrel tilt, 3-slot drum names, and WebCast payload
        audienceVm.UpdateContestantDrawFrame(
            isSpinning: true,
            isWinnerSelected: false,
            displayName: "John McLamb",
            subtitle: "Evaluating...",
            eligibleCount: 25,
            prevName: "Sarah O'Neal",
            nextName: "DeaR",
            progressPercent: 64.0,
            phaseText: "SCANNING...",
            telemetryText: "SEED 0x1234",
            tickIndex: 0);

        Assert.True(audienceVm.DrawChasePhase);
        Assert.False(audienceVm.DrawChasePhaseInverse);
        Assert.True(audienceVm.DrawBarrelTiltAngle > 0);

        audienceVm.UpdateContestantDrawFrame(
            isSpinning: true,
            isWinnerSelected: false,
            displayName: "DeaR",
            subtitle: "Evaluating...",
            eligibleCount: 25,
            prevName: "John McLamb",
            nextName: "Tyler Brooks",
            progressPercent: 72.0,
            phaseText: "NARROWING...",
            telemetryText: "SEED 0x5678",
            tickIndex: 1);

        Assert.False(audienceVm.DrawChasePhase);
        Assert.True(audienceVm.DrawChasePhaseInverse);
        Assert.True(audienceVm.DrawBarrelTiltAngle < 0);

        var payload = audienceVm.ToBroadcastPayload();
        Assert.True(payload.IsDrawSpinning);
        Assert.Equal("John McLamb", payload.DrawPrevName);
        Assert.Equal("DeaR", payload.DrawCurrentName);
        Assert.Equal("Tyler Brooks", payload.DrawNextName);
        Assert.Equal(72.0, payload.DrawProgressPercent);

        // 4. Verify Pre-Game Announcement screen incorporates QR code & data URI when Phone Sign-In is active, and restores right barrel when disabled
        string sampleUrl = "http://192.168.1.50:8088/apply";
        string qrDataUri = DealDisplayManager.GenerateQrCodeDataUri(sampleUrl);
        Assert.StartsWith("data:image/png;base64,", qrDataUri, StringComparison.Ordinal);

        audienceVm.UpdateJoinPortalState(showQr: true, sampleUrl, qrImage: null, eligibleCount: 12, qrDataUri: qrDataUri);
        Assert.True(audienceVm.ShowJoinQrCard);
        Assert.False(audienceVm.ShowSymmetricRightBarrel);
        Assert.Equal("🎟️ 12 PLAYERS ENTERED", audienceVm.DrawEntriesBadgeText);
        Assert.Equal(qrDataUri, audienceVm.ToBroadcastPayload().JoinQrDataUri);

        audienceVm.UpdateJoinPortalState(showQr: false, sampleUrl, qrImage: null, eligibleCount: 12, qrDataUri: qrDataUri);
        Assert.False(audienceVm.ShowJoinQrCard);
        Assert.True(audienceVm.ShowSymmetricRightBarrel);
        Assert.Equal(string.Empty, audienceVm.ToBroadcastPayload().JoinQrDataUri);

        // Verify AllowPhoneSignIn persists in SQLite DealSettings
        var settings = db.LoadSettings();
        Assert.True(settings.AllowPhoneSignIn);
        settings.AllowPhoneSignIn = false;
        db.SaveSettings(settings);
        Assert.False(db.LoadSettings().AllowPhoneSignIn);
    }

    [Fact]
    public async Task CaseReveal_DelaysSideBadgeEliminationUntilAfterReturningToGameBoard_AndSupportsBriefcaseAndBarrelStyles()
    {
        var ct = TestContext.Current.CancellationToken;
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();

        // 1. Default visual style is ClassicBriefcase (with BourbonBarrel selectable and persisted)
        Assert.Equal(CaseVisualStyle.ClassicBriefcase, settings.CaseVisualStyle);

        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel
        {
            RevealOpenSoundDelayMs = 15,
            RevealOverlayHoldMs = 25,
            BadgeClearDelayMs = 110,
            PostBadgeClearSceneHoldMs = 30
        };
        using var sound = new DealSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        Assert.True(hostVm.IsBriefcaseStyle);
        Assert.False(hostVm.IsBarrelStyle);
        Assert.True(audienceVm.IsBriefcaseStyle);
        Assert.False(audienceVm.IsBarrelStyle);
        Assert.False(audienceVm.ToBroadcastPayload().IsBarrelStyle);

        // Switch to BourbonBarrels via SettingsViewModel and confirm persistence + live propagation
        var settingsVm = new SettingsViewModel(db, settings, hostVm.ApplySettings, _ => { })
        {
            CaseVisualStyleIndex = (int)CaseVisualStyle.BourbonBarrel
        };
        settingsVm.SaveSettingsCommand.Execute(null);

        Assert.Equal(CaseVisualStyle.BourbonBarrel, db.LoadSettings().CaseVisualStyle);
        Assert.True(hostVm.IsBarrelStyle);
        Assert.False(hostVm.IsBriefcaseStyle);
        Assert.True(audienceVm.IsBarrelStyle);
        Assert.True(audienceVm.ToBroadcastPayload().IsBarrelStyle);

        // Switch back to ClassicBriefcase
        settingsVm.CaseVisualStyleIndex = (int)CaseVisualStyle.ClassicBriefcase;
        settingsVm.SaveSettingsCommand.Execute(null);
        Assert.True(hostVm.IsBriefcaseStyle);

        // 2. Start a game and open a case: side dollar badge MUST stay un-eliminated during the reveal AND right after returning to the Game Board!
        hostVm.ContestantName = "Morgan";
        hostVm.StartNewGame();
        Assert.True(engine.SelectContestantCase(1));

        var targetCase = engine.Cases.First(c => c.CaseNumber == 2);
        decimal openedAmount = targetCase.Amount;
        var allSideSlots = audienceVm.LowSlots.Concat(audienceVm.HighSlots).ToList();
        var matchingSlot = Assert.Single(allSideSlots, s => s.Amount == openedAmount);

        Assert.True(engine.InteractWithCase(2, suspenseMode: false));

        // Immediately during case-opening overlay: overlay is visible, side badge is NOT eliminated yet (it is pending elimination)
        Assert.True(audienceVm.IsRevealAnimationVisible);
        Assert.False(matchingSlot.IsEliminated);
        Assert.True(matchingSlot.IsPendingElimination);

        // Wait for the case-opening overlay to finish and return to the Game Board (before BadgeClearDelayMs elapses)
        await Task.Delay(65, ct);
        Assert.False(audienceVm.IsRevealAnimationVisible);
        Assert.Equal(AudienceSceneMode.GameBoard, audienceVm.EffectiveScene);
        Assert.False(matchingSlot.IsEliminated);
        Assert.True(matchingSlot.IsPendingElimination);

        // Wait for the post-return pause (BadgeClearDelayMs) to finish: NOW the side dollar badge clears!
        await Task.Delay(120, ct);
        Assert.True(matchingSlot.IsEliminated);
        Assert.False(matchingSlot.IsPendingElimination);
    }

    [Fact]
    public void MulligansGamePreset_AndVenueBrandingOptions_PersistAndSyncAcrossAudienceAndPortal()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();

        // 1. Verify "Mulligan's Game - 26 cases ($1 - $1000)" built-in preset has exact 26 amounts from $1 up to $1,000
        var presets = db.GetAllPresets();
        var mulligans = Assert.Single(presets, p => p.Name == "Mulligan's Game - 26 cases ($1 - $1000)");
        Assert.True(mulligans.IsBuiltIn);
        Assert.Equal(26, mulligans.CaseCount);
        Assert.Equal(1000m, mulligans.TopPrize);

        // Verify BankerEngine rounds to exact cents ($00.00) rather than whole-dollar steps and formats with 2 decimals
        Assert.Equal(147.83m, BankerEngine.RoundForShow(147.834m, 1000m));
        Assert.Equal("$147.83", CurrencyFormatter.FormatOffer(147.83m));
        Assert.Equal("$150.00", CurrencyFormatter.FormatOffer(150m));

        decimal[] expectedAmounts =
        [
            1m, 3m, 5m, 10m, 15m, 20m, 25m, 30m, 35m, 40m, 45m, 50m, 60m,
            70m, 80m, 90m, 100m, 125m, 150m, 175m, 200m, 300m, 400m, 500m, 750m, 1000m
        ];
        Assert.Equal(expectedAmounts, mulligans.Slots.Select(s => s.Amount).ToArray());

        // 2. Create a valid 1x1 PNG venue logo on disk and configure Venue Branding in SettingsViewModel
        string logoPath = Path.Combine(_tempDir, "mulligans_logo.png");
        byte[] onePxPng = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==");
        File.WriteAllBytes(logoPath, onePxPng);

        var settings = db.LoadSettings();
        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new DealSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });
        var drawVm = new ContestantDrawViewModel(
            db, displayManager: null, audienceVm, sound, settings,
            () => "$1,000", _ => { }, _ => { }, _ => { });

        var settingsVm = new SettingsViewModel(db, settings, updated =>
        {
            hostVm.ApplySettings(updated);
            drawVm.ApplySettings(updated);
        }, _ => { })
        {
            EnableVenueBranding = true,
            VenueName = "Mulligan's",
            VenueTagline = "Thursday $1,000 Night • Cold Drafts",
            VenueLogoPath = logoPath,
            VenueBrandColorIndex = 1 // Irish / Pub Emerald (#10B981)
        };
        Assert.True(settingsVm.HasVenueLogo);
        settingsVm.SaveSettingsCommand.Execute(null);

        var reloaded = db.LoadSettings();
        Assert.True(reloaded.EnableVenueBranding);
        Assert.Equal("Mulligan's", reloaded.VenueName);
        Assert.Equal("Thursday $1,000 Night • Cold Drafts", reloaded.VenueTagline);
        Assert.Equal(logoPath, reloaded.VenueLogoPath);
        Assert.Equal("#10B981", reloaded.VenueBrandColorHex);

        Assert.True(audienceVm.IsVenueBrandingEnabled);
        Assert.True(audienceVm.ShowVenueLogo);
        Assert.True(audienceVm.ShowBoardVenueTagline);
        Assert.False(audienceVm.ShowBoardDefaultFooter);
        Assert.Equal("#10B981", audienceVm.VenueBrandAccentHex);
        Assert.StartsWith("data:image/png;base64,", audienceVm.VenueLogoDataUri, StringComparison.Ordinal);

        var castPayload = audienceVm.ToBroadcastPayload();
        Assert.Equal("Mulligan's", castPayload.VenueName);
        Assert.Equal("Thursday $1,000 Night • Cold Drafts", castPayload.VenueTagline);
        Assert.Equal("#10B981", castPayload.VenueBrandAccentHex);
        Assert.StartsWith("data:image/png;base64,", castPayload.VenueLogoDataUri, StringComparison.Ordinal);

        var portalInfo = drawVm.BuildPortalInfo();
        Assert.Equal("Mulligan's", portalInfo.VenueName);
        Assert.Equal("Thursday $1,000 Night • Cold Drafts", portalInfo.VenueTagline);
        Assert.Equal("#10B981", portalInfo.VenueBrandColorHex);
        Assert.StartsWith("data:image/png;base64,", portalInfo.VenueLogoDataUri, StringComparison.Ordinal);

        // 3. Disabling EnableVenueBranding hides venue branding everywhere while keeping saved values intact on disk
        settingsVm.EnableVenueBranding = false;
        settingsVm.SaveSettingsCommand.Execute(null);

        Assert.False(audienceVm.IsVenueBrandingEnabled);
        Assert.False(audienceVm.ShowVenueLogo);
        Assert.False(audienceVm.ShowPreGameVenueLine);
        Assert.False(audienceVm.ShowBoardVenueTagline);
        Assert.True(audienceVm.ShowBoardDefaultFooter);
        Assert.Equal(string.Empty, audienceVm.VenueName);
        Assert.Equal(string.Empty, audienceVm.ToBroadcastPayload().VenueLogoDataUri);

        var unbrandedPortal = drawVm.BuildPortalInfo();
        Assert.Equal(string.Empty, unbrandedPortal.VenueName);
        Assert.Equal(string.Empty, unbrandedPortal.VenueLogoDataUri);
        Assert.Equal("Mulligan's", db.LoadSettings().VenueName);
    }

    [Fact]
    public void AudienceDisplay_ShowsChronologicalPreviousBankerOffers_WithoutDuplicatingCurrentPendingOffer()
    {
        var preset = PrizeBoardPreset.CreateBuiltInPresets().First(p => p.Name == "Mulligan's Game - 26 cases ($1 - $1000)");
        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        var settings = new DealSettings();

        engine.StartNewGame(preset, "Sarah O'Neal", "DJ Dennis", "Mulligan's");
        Assert.True(engine.SelectContestantCase(1));

        // Round 1: trigger Banker offer ($45.25) -> Pending offer is shown in big center card, so PreviousOffers is still empty
        Assert.True(engine.TriggerBankerCallNow());
        Assert.True(engine.PresentBankerOffer(45.25m));
        audienceVm.SyncFromEngine(engine, settings, AudienceSceneMode.Auto);

        Assert.Equal("$45.25", audienceVm.FormattedBankerOffer);
        Assert.False(audienceVm.HasPreviousOffers);
        Assert.Empty(audienceVm.PreviousOffers);

        // Reject Round 1 ("NO DEAL") -> now Round 1 ($45.25) appears in PreviousOffers on the Live Game Board!
        Assert.True(engine.RejectDeal(allowSwapAtFinalTwo: true));
        audienceVm.SyncFromEngine(engine, settings, AudienceSceneMode.Auto);

        Assert.True(audienceVm.HasPreviousOffers);
        var rd1 = Assert.Single(audienceVm.PreviousOffers);
        Assert.Equal("RD 1", rd1.RoundLabel);
        Assert.Equal("$45.25", rd1.FormattedAmount);
        Assert.False(rd1.IsDealAccepted);

        // Second early call resumes Round 1: present a second offer ($118.60) -> PreviousOffers shows RD 1 ($45.25) without duplicating active $118.60
        Assert.True(engine.TriggerBankerCallNow());
        Assert.True(engine.PresentBankerOffer(118.60m));
        audienceVm.SyncFromEngine(engine, settings, AudienceSceneMode.Auto);

        Assert.Equal("$118.60", audienceVm.FormattedBankerOffer);
        Assert.Single(audienceVm.PreviousOffers);
        Assert.Equal("$45.25", audienceVm.PreviousOffers[0].FormattedAmount);

        // Accept Round 2 DEAL ($118.60) -> FinalResult shows full offer history (RD 1 + RD 2 ✓) on Audience & BrowserCast
        Assert.True(engine.AcceptDeal());
        audienceVm.SyncFromEngine(engine, settings, AudienceSceneMode.Auto);

        Assert.Equal(2, audienceVm.PreviousOffers.Count);
        Assert.Equal("RD 1", audienceVm.PreviousOffers[0].RoundLabel);
        Assert.Equal("$45.25", audienceVm.PreviousOffers[0].FormattedAmount);
        Assert.Equal("RD 1 ✓", audienceVm.PreviousOffers[1].RoundLabel);
        Assert.Equal("$118.60", audienceVm.PreviousOffers[1].FormattedAmount);
        Assert.True(audienceVm.PreviousOffers[1].IsDealAccepted);
        Assert.True(audienceVm.PreviousOffers[1].IsHighestOffer);

        var castPayload = audienceVm.ToBroadcastPayload();
        Assert.Equal(2, castPayload.PreviousOffers.Count);
        Assert.Equal("$118.60", castPayload.PreviousOffers[1].FormattedAmount);
        Assert.True(castPayload.PreviousOffers[1].IsDealAccepted);
    }

    [Fact]
    public void MulligansAlgorithm_AutoActivatesOnMulligansBoard_MatchesPowerPointEvBands_AndPreventsBelowMinimumBug()
    {
        var preset = PrizeBoardPreset.CreateBuiltInPresets()
            .First(p => p.Name == "Mulligan's Game - 26 cases ($1 - $1000)");

        var deterministicMap = preset.Slots
            .Select((s, idx) => (CaseNumber: idx + 1, s.Amount))
            .ToDictionary(x => x.CaseNumber, x => x.Amount);

        var game1 = new DealGameEngine();
        // Even if Generous/Stingy/Wildcard is passed or assigned afterward, Mulligan's Game stays locked to BankerPersonality.Mulligan
        game1.StartNewGame(preset, "Player One", "Guest DJ", "Mulligan's", BankerPersonality.Generous, deterministicMap);

        Assert.True(game1.IsMulliganAlgorithmLocked);
        Assert.Equal(BankerPersonality.Mulligan, game1.BankerPersonality);

        game1.BankerPersonality = BankerPersonality.Stingy;
        Assert.Equal(BankerPersonality.Mulligan, game1.BankerPersonality);

        // Non-Mulligan boards cannot be assigned BankerPersonality.Mulligan
        var nonMulliganEngine = new DealGameEngine();
        var classicPreset = PrizeBoardPreset.CreateBuiltInPresets().First(p => p.CaseCount == 16);
        nonMulliganEngine.StartNewGame(classicPreset, "Alex", "Guest DJ", "Pub", BankerPersonality.Mulligan);
        Assert.False(nonMulliganEngine.IsMulliganAlgorithmLocked);
        Assert.Equal(BankerPersonality.Classic, nonMulliganEngine.BankerPersonality);

        static void PlayRoundAndAssertInPowerPointBand(
            DealGameEngine eng,
            decimal[] amountsToOpen,
            decimal expectedExactOffer,
            double pptMinRatio,
            double pptMaxRatio)
        {
            foreach (decimal amt in amountsToOpen)
            {
                var target = eng.Cases.First(c => !c.IsOpened && !c.IsContestantCase && c.Amount == amt);
                Assert.True(eng.InteractWithCase(target.CaseNumber, suspenseMode: false));
            }

            Assert.Equal(GamePhase.BankerCalling, eng.Phase);
            Assert.Equal(expectedExactOffer, eng.SuggestedBankerOffer);

            var rem = eng.Cases.Where(c => !c.IsOpened).Select(c => c.Amount).ToList();
            decimal ev = rem.Average();
            double ratio = (double)(expectedExactOffer / ev);
            Assert.InRange(ratio, pptMinRatio, pptMaxRatio);
            Assert.InRange(expectedExactOffer, rem.Min(), rem.Max());

            Assert.True(eng.PresentBankerOffer());
            Assert.Equal(expectedExactOffer, eng.CurrentBankerOffer);
            Assert.True(eng.RejectDeal(allowSwapAtFinalTwo: true));
        }

        // === LIVE GAME 1 (Rounds 1-5) — every offer sits squarely inside Mulligan's PowerPoint Offer/EV band ===
        int g1MyCase = game1.Cases.First(c => c.Amount == 400m).CaseNumber;
        Assert.True(game1.SelectContestantCase(g1MyCase));

        PlayRoundAndAssertInPowerPointBand(game1, [20m, 70m, 125m, 150m, 300m, 500m], 23.79m, 0.094, 0.193);
        PlayRoundAndAssertInPowerPointBand(game1, [10m, 15m, 40m, 3m, 45m],           37.11m, 0.109, 0.225);
        PlayRoundAndAssertInPowerPointBand(game1, [1000m, 1m, 60m, 30m],              44.85m, 0.163, 0.336);
        PlayRoundAndAssertInPowerPointBand(game1, [50m, 200m, 175m],                  66.13m, 0.218, 0.450);
        PlayRoundAndAssertInPowerPointBand(game1, [750m, 80m],                        47.72m, 0.300, 0.612);

        // === LIVE GAME 2 (All 9 Rounds down to Final Two [125, 750]) ===
        var game2 = new DealGameEngine();
        game2.StartNewGame(preset, "Player Two", "Guest DJ", "Mulligan's", BankerPersonality.Classic, deterministicMap);
        Assert.Equal(BankerPersonality.Mulligan, game2.BankerPersonality);

        int g2MyCase = game2.Cases.First(c => c.Amount == 750m).CaseNumber;
        Assert.True(game2.SelectContestantCase(g2MyCase));

        PlayRoundAndAssertInPowerPointBand(game2, [40m, 70m, 35m, 60m, 150m, 80m], 30.50m,  0.094, 0.193);
        PlayRoundAndAssertInPowerPointBand(game2, [3m, 20m, 45m, 5m, 400m],        40.98m,  0.109, 0.225);
        PlayRoundAndAssertInPowerPointBand(game2, [10m, 300m, 15m, 500m],          61.66m,  0.163, 0.336);
        PlayRoundAndAssertInPowerPointBand(game2, [30m, 200m, 1000m],              54.45m,  0.218, 0.450);
        PlayRoundAndAssertInPowerPointBand(game2, [50m, 25m],                      103.67m, 0.300, 0.612);
        PlayRoundAndAssertInPowerPointBand(game2, [1m],                            153.74m, 0.384, 0.795);
        PlayRoundAndAssertInPowerPointBand(game2, [175m],                          169.90m, 0.384, 0.795);
        PlayRoundAndAssertInPowerPointBand(game2, [90m],                           220.65m, 0.384, 0.795);
        PlayRoundAndAssertInPowerPointBand(game2, [100m],                          311.54m, 0.384, 0.795);

        Assert.Equal(GamePhase.FinalTwoDecision, game2.Phase);

        // Verify extreme Final Two boards ([1, 1000], [50, 125], [80, 90]) never under-offer below MinRemaining (unlike PowerPoint's $35.50 bug on [50, 125])
        var split1And1000 = BankerEngine.CalculateOffer([1m, 1000m], 26, 9, BankerPersonality.Mulligan, previousRoundExpectedValue: 350m);
        Assert.Equal(360.30m, split1And1000.SuggestedOffer);

        var tight50And125 = BankerEngine.CalculateOffer([50m, 125m], 26, 9, BankerPersonality.Mulligan, previousRoundExpectedValue: 116.67m);
        Assert.Equal(56.08m, tight50And125.SuggestedOffer);
        Assert.True(tight50And125.SuggestedOffer >= 50m);

        var tight80And90 = BankerEngine.CalculateOffer([80m, 90m], 26, 9, BankerPersonality.Mulligan, previousRoundExpectedValue: 390m);
        Assert.InRange(tight80And90.SuggestedOffer, 80m, 90m);

        // Equal-valued remaining cases ([50, 50]) and tight high-floor early rounds ([100, 125, ..., 200] in Round 1) never drop below MinRemaining
        foreach (var p in Enum.GetValues<BankerPersonality>())
        {
            var equalPair = BankerEngine.CalculateOffer([50m, 50m], 26, 9, p);
            Assert.True(equalPair.SuggestedOffer >= 50m);

            var tightEarly = BankerEngine.CalculateOffer([100m, 110m, 120m, 130m, 140m, 150m], 26, 1, p);
            Assert.True(tightEarly.SuggestedOffer >= 100m);
        }

        // Manual custom offers, Proveout offers, and Host -10% NudgeDown also never drop below MinRemainingAmount
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var floorEngine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new DealSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(floorEngine, db, sound, audienceVm, db.LoadSettings(), _ => { }, () => { });

        floorEngine.StartNewGame(preset, "Floor Test", "Guest DJ", "Mulligan's", BankerPersonality.Mulligan, deterministicMap);
        Assert.True(floorEngine.SelectContestantCase(floorEngine.Cases.First(c => c.Amount == 500m).CaseNumber));
        // Eliminate all low cases $1..$45 so MinRemainingAmount becomes $50.00!
        foreach (decimal low in new[] { 1m, 3m, 5m, 10m, 15m, 20m, 25m, 30m, 35m, 40m, 45m })
        {
            var c = floorEngine.Cases.First(x => !x.IsOpened && !x.IsContestantCase && x.Amount == low);
            Assert.True(floorEngine.InteractWithCase(c.CaseNumber, suspenseMode: false));
            if (floorEngine.Phase == GamePhase.BankerCalling)
            {
                Assert.True(floorEngine.PresentBankerOffer());
                Assert.True(floorEngine.CurrentBankerOffer >= floorEngine.MinRemainingAmount);
                Assert.True(floorEngine.RejectDeal(allowSwapAtFinalTwo: true));
            }
        }

        Assert.Equal(50m, floorEngine.MinRemainingAmount);
        Assert.True(floorEngine.TriggerBankerCallNow());

        // Attempting to present $12.00 when MinRemainingAmount is $50.00 clamps up to $50.00
        hostVm.CustomOfferInput = "12.00";
        hostVm.ShowBankerOfferCommand.Execute(null);
        Assert.Equal(50m, floorEngine.CurrentBankerOffer);
        Assert.Equal("50.00", hostVm.CustomOfferInput);

        // Repeatedly clicking -10% NudgeOfferDown never goes below $50.00
        hostVm.NudgeOfferDownCommand.Execute(null);
        hostVm.NudgeOfferDownCommand.Execute(null);
        Assert.Equal("50.00", hostVm.CustomOfferInput);

        // Accept Deal, start Proveout, and verify Proveout offer also enforces >= MinRemainingAmount
        Assert.True(floorEngine.AcceptDeal());
        Assert.True(floorEngine.StartProveout());
        Assert.True(floorEngine.ShowProveoutOfferNow(customOfferAmount: 5m));
        Assert.Equal(50m, floorEngine.CurrentBankerOffer);
    }

    [Fact]
    public async Task NewGame_HoldsOpeningScreenWithHostNameUntilReleased_AndSupportsWinnerPhotoBackdropAtGameEnd()
    {
        var ct = TestContext.Current.CancellationToken;
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        settings.HostName = "DJ Dennis & Kristy";
        settings.VenueName = "Mulligan's";
        db.SaveSettings(settings);

        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new DealSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        // 1. Clicking New Game starts the Opening Screen and HOLDS it in place (including Host Name) until released by Host
        hostVm.ContestantName = "sarah o'neal";
        hostVm.StartNewGame();

        Assert.True(audienceVm.IsOpeningIntroVisible);
        Assert.Equal(1, audienceVm.OpeningIntroSequenceId);
        Assert.Contains("SARAH O'NEAL", audienceVm.OpeningIntroSubtitle);
        Assert.Contains("TOP PRIZE", audienceVm.OpeningIntroSubtitle);
        Assert.Contains("DJ Dennis & Kristy", audienceVm.OpeningIntroHostLine);
        Assert.True(audienceVm.ShowOpeningIntroHostLine);

        // Verify it stays held across time (does NOT auto-dismiss before host releases it)
        await Task.Delay(120, ct);
        Assert.True(audienceVm.IsOpeningIntroVisible);

        var heldPayload = audienceVm.ToBroadcastPayload();
        Assert.True(heldPayload.IsOpeningIntroVisible);
        Assert.Contains("DJ Dennis & Kristy", heldPayload.OpeningIntroHostLine);

        // 2. Verify DealWebCastServer serves the bundled Slide 1 background & logo graphics cleanly
        int port = Random.Shared.Next(34000, 44000);
        using var server = new DealWebCastServer(() => audienceVm.ToBroadcastPayload());
        Assert.True(server.Start(port));

        using var http = new HttpClient();
        byte[] bgBytes = await http.GetByteArrayAsync($"http://127.0.0.1:{port}/assets/opening-bg.jpg", ct);
        byte[] logoBytes = await http.GetByteArrayAsync($"http://127.0.0.1:{port}/assets/opening-logo.png", ct);
        Assert.True(bgBytes.Length > 50_000);
        Assert.True(logoBytes.Length > 10_000);
        server.Stop();

        // 3. Host clicks Release Opening Screen -> smoothly crossfades screen & ramps down audio before removing overlay
        audienceVm.OpeningIntroFadeOutMs = 120;
        int capturedFadeMs = 0;
        audienceVm.OpeningIntroFadeOutStarted += (_, ms) => capturedFadeMs = ms;

        hostVm.ReleaseOpeningScreenCommand.Execute(null);
        Assert.Equal(120, capturedFadeMs);
        Assert.True(audienceVm.IsOpeningIntroFadingOut);
        Assert.False(audienceVm.ShowReleaseOpeningBanner);
        Assert.True(audienceVm.IsOpeningIntroVisible);
        Assert.True(audienceVm.ToBroadcastPayload().IsOpeningIntroFadingOut);

        await Task.Delay(230, ct);
        Assert.False(audienceVm.IsOpeningIntroFadingOut);
        Assert.False(audienceVm.IsOpeningIntroVisible);
        Assert.Equal(AudienceSceneMode.GameBoard, audienceVm.EffectiveScene);

        // 4. Finish game with an accepted Deal ($294.27) and toggle Winner Photo Backdrop for photo session!
        Assert.True(engine.SelectContestantCase(1));
        Assert.True(engine.TriggerBankerCallNow());
        Assert.True(engine.PresentBankerOffer(294.27m));
        Assert.True(engine.AcceptDeal());

        Assert.True(hostVm.IsGameOver);
        Assert.Equal(AudienceSceneMode.FinalResult, audienceVm.EffectiveScene);
        Assert.False(audienceVm.IsPhotoBackdropVisible);

        bool photoEventFired = false;
        audienceVm.PhotoBackdropActivated += (_, _) => photoEventFired = true;

        hostVm.TogglePhotoBackdropCommand.Execute(null);
        Assert.True(photoEventFired);
        Assert.True(hostVm.IsScenePhotoBackdrop);
        Assert.True(audienceVm.IsPhotoBackdropVisible);
        Assert.Equal("PhotoBackdrop", audienceVm.ToBroadcastPayload().EffectiveScene);
        Assert.Equal("Sarah O'Neal", audienceVm.PhotoWinnerName);
        Assert.Equal("$294.27", audienceVm.PhotoAmountWon);
        Assert.Contains("DJ Dennis & Kristy", audienceVm.PhotoHostLine);
        Assert.True(audienceVm.ShowPhotoHostLine);

        var photoPayload = audienceVm.ToBroadcastPayload();
        Assert.Equal("Sarah O'Neal", photoPayload.PhotoWinnerName);
        Assert.Equal("$294.27", photoPayload.PhotoAmountWon);
        Assert.Contains("DJ Dennis & Kristy", photoPayload.PhotoHostLine);

        // Toggling Photo Backdrop a second time returns cleanly to FinalResult
        hostVm.TogglePhotoBackdropCommand.Execute(null);
        Assert.False(hostVm.IsScenePhotoBackdrop);
        Assert.False(audienceVm.IsPhotoBackdropVisible);
        Assert.Equal(AudienceSceneMode.FinalResult, audienceVm.EffectiveScene);
    }

    [Fact]
    public async Task PubOakBriefcaseStyle_HasZeroBarrelTextOutsideSettings_AndMigratesLegacyBarrelBadge()
    {
        var ct = TestContext.Current.CancellationToken;
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();

        var settings = db.LoadSettings();
        settings.CaseVisualStyle = CaseVisualStyle.BourbonBarrel;
        settings.PreGameEditionBadge = "🥃 BOURBON BARREL EDITION";
        db.SaveSettings(settings);

        // Legacy default barrel badge migrates to LIVE GAME SHOW EDITION even when Oak style is active
        var migrated = db.LoadSettings();
        Assert.Equal(CaseVisualStyle.BourbonBarrel, migrated.CaseVisualStyle);
        Assert.Equal("💼 LIVE GAME SHOW EDITION", migrated.PreGameEditionBadge);

        // Blank badge fallback also stays free of barrel wording in Oak style
        migrated.PreGameEditionBadge = string.Empty;
        var engine = new DealGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        audienceVm.SyncFromEngine(engine, migrated, AudienceSceneMode.Auto);
        Assert.True(audienceVm.IsBarrelStyle);
        Assert.Equal("💼 LIVE GAME SHOW EDITION", audienceVm.PreGameEditionBadge);
        Assert.DoesNotContain("BARREL", audienceVm.PreGameEditionBadge, StringComparison.OrdinalIgnoreCase);

        // WebCast /board and /apply HTML contain zero visible barrel titles
        int port = Random.Shared.Next(34000, 44000);
        using var server = new DealWebCastServer(() => audienceVm.ToBroadcastPayload());
        Assert.True(server.Start(port));

        using var http = new HttpClient();
        string boardHtml = await http.GetStringAsync($"http://127.0.0.1:{port}/board", ct);
        string applyHtml = await http.GetStringAsync($"http://127.0.0.1:{port}/apply", ct);
        server.Stop();

        Assert.DoesNotContain("BOURBON BARREL", boardHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SINGLE BARREL", boardHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CHARRED WHITE OAK", boardHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("BOURBON BARREL", applyHtml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OptionalShowAudioSuite_SupportsExternalSoundsFolder_SynthesizedFallback_AndPersistsBgmSetting()
    {
        string tempSoundsDir = Path.Combine(Path.GetTempPath(), $"dond_sounds_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempSoundsDir);
        try
        {
            string fakeMp3 = Path.Combine(tempSoundsDir, "custom_test_cue.mp3");
            string fakeWav = Path.Combine(tempSoundsDir, "custom_wav_cue.wav");
            File.WriteAllBytes(fakeMp3, [0x49, 0x44, 0x33]);
            File.WriteAllBytes(fakeWav, [0x52, 0x49, 0x46, 0x46]);

            using var sound = new DealSoundService(tempSoundsDir) { IsEnabled = false };
            Assert.Equal(fakeMp3, sound.ResolveExternalAudioPath("custom_test_cue"));
            Assert.Equal(fakeWav, sound.ResolveExternalAudioPath("custom_wav_cue"));
            Assert.True(sound.HasCustomAudio("custom_test_cue"));
            Assert.True(sound.HasCustomAudio("custom_wav_cue"));
            Assert.Null(sound.ResolveExternalAudioPath("nonexistent_cue_xyz"));
            Assert.False(sound.HasCustomAudio("nonexistent_cue_xyz"));

            var db = new DealDatabaseService(_dbPath);
            db.Initialize();
            var settings = db.LoadSettings();
            Assert.True(settings.EnableBackgroundMusic);

            var engine = new DealGameEngine(sound);
            var audienceVm = new AudienceDisplayViewModel();
            var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

            Assert.True(hostVm.IsBgmEnabled);
            Assert.True(sound.IsBgmEnabled);

            hostVm.IsBgmEnabled = false;
            Assert.False(sound.IsBgmEnabled);
            Assert.False(db.LoadSettings().EnableBackgroundMusic);

            hostVm.IsBgmEnabled = true;
            Assert.True(sound.IsBgmEnabled);
            Assert.True(db.LoadSettings().EnableBackgroundMusic);

            // Execute all DJ Soundboard commands safely (works both with local audio files and with synthesized fallbacks)
            hostVm.SfxChooseCaseCommand.Execute(null);
            hostVm.SfxPhoneRingCommand.Execute(null);
            hostVm.SfxDrumrollCommand.Execute(null);
            hostVm.SfxGroanCommand.Execute(null);
            hostVm.SfxDealCommand.Execute(null);
            hostVm.SfxNoDealCommand.Execute(null);
            hostVm.SfxFanfareCommand.Execute(null);
            hostVm.SfxStopAllCommand.Execute(null);
        }
        finally
        {
            try { if (Directory.Exists(tempSoundsDir)) Directory.Delete(tempSoundsDir, recursive: true); } catch { }
        }
    }

    [Fact]
    public async Task BadgeRemovalMode_SupportsCustomAutoDelaySeconds_AndManualHostRemovalViaButtonOrPrizeSlotClick()
    {
        var ct = TestContext.Current.CancellationToken;
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();

        var settings = db.LoadSettings();
        Assert.Equal(BadgeRemovalMode.Automatic, settings.BadgeRemovalMode);
        Assert.Equal(2.5, settings.BadgeAutoRemoveSeconds);

        using var sound = new DealSoundService { IsEnabled = false };
        var engine = new DealGameEngine(sound);
        var audienceVm = new AudienceDisplayViewModel
        {
            RevealOpenSoundDelayMs = 10,
            RevealOverlayHoldMs = 15,
            PostBadgeClearSceneHoldMs = 20,
            OpeningIntroFadeOutMs = 0
        };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        // 1. Configure Manual by Host mode via SettingsViewModel and verify persistence
        var settingsVm = new SettingsViewModel(db, settings, hostVm.ApplySettings, _ => { })
        {
            BadgeRemovalModeIndex = (int)BadgeRemovalMode.ManualByHost,
            BadgeAutoRemoveSeconds = 0.5
        };
        Assert.False(settingsVm.IsAutoBadgeRemovalSelected);
        Assert.Equal("0.5 sec", settingsVm.BadgeAutoRemoveSecondsLabel);
        settingsVm.SaveSettingsCommand.Execute(null);

        var reloaded = db.LoadSettings();
        Assert.Equal(BadgeRemovalMode.ManualByHost, reloaded.BadgeRemovalMode);
        Assert.Equal(0.5, reloaded.BadgeAutoRemoveSeconds);
        Assert.Equal(500, audienceVm.BadgeClearDelayMs);

        // 2. Start a game and open Case #2 in Manual mode -> badge stays lit until Host removes it via ClearPendingBadgeCommand
        hostVm.ContestantName = "Riley";
        hostVm.StartNewGame();
        hostVm.ReleaseOpeningScreenCommand.Execute(null);
        Assert.True(engine.SelectContestantCase(1));

        decimal amountCase2 = engine.Cases.First(c => c.CaseNumber == 2).Amount;
        var slotCase2 = Assert.Single(audienceVm.LowSlots.Concat(audienceVm.HighSlots), s => s.Amount == amountCase2);

        Assert.True(engine.InteractWithCase(2, suspenseMode: false));

        // Wait past overlay return + longer than 100ms -> in Manual mode, badge MUST stay pending & highlighted on BOTH Audience and Host screens!
        await WaitUntilAsync(() => audienceVm.IsAwaitingBadgeClear, ct);
        Assert.False(audienceVm.IsRevealAnimationVisible);
        Assert.True(audienceVm.IsAwaitingBadgeClear);
        Assert.True(audienceVm.IsManualBadgeClearMode);
        Assert.True(slotCase2.IsPendingElimination);
        Assert.False(slotCase2.IsEliminated);
        var hostSlotCase2 = Assert.Single(hostVm.LowSlots.Concat(hostVm.HighSlots), s => s.Amount == amountCase2);
        Assert.True(hostSlotCase2.IsPendingElimination);
        Assert.False(hostSlotCase2.IsEliminated);
        var pendingPayload = audienceVm.ToBroadcastPayload();
        Assert.Contains(pendingPayload.LowSlots.Concat(pendingPayload.HighSlots), s => s.IsPendingElimination);

        // Host clicks 'Remove Dollar Badge' -> badge clears immediately on BOTH Host and Audience screens!
        hostVm.ClearPendingBadgeCommand.Execute(null);
        await WaitUntilAsync(() => slotCase2.IsEliminated && hostSlotCase2.IsEliminated, ct);
        Assert.False(audienceVm.IsAwaitingBadgeClear);
        Assert.False(slotCase2.IsPendingElimination);
        Assert.True(slotCase2.IsEliminated);
        Assert.False(hostSlotCase2.IsPendingElimination);
        Assert.True(hostSlotCase2.IsEliminated);

        // 3. Open Case #3 in Manual mode and verify clicking the highlighted PrizeSlot directly on the Host's Prize Board also removes it!
        decimal amountCase3 = engine.Cases.First(c => c.CaseNumber == 3).Amount;
        var slotCase3 = Assert.Single(audienceVm.LowSlots.Concat(audienceVm.HighSlots), s => s.Amount == amountCase3);

        Assert.True(engine.InteractWithCase(3, suspenseMode: false));
        await WaitUntilAsync(() => audienceVm.IsAwaitingBadgeClear, ct);
        Assert.True(audienceVm.IsAwaitingBadgeClear);
        Assert.True(slotCase3.IsPendingElimination);

        hostVm.ClickPrizeSlotCommand.Execute(slotCase3);
        await WaitUntilAsync(() => slotCase3.IsEliminated, ct);
        Assert.False(audienceVm.IsAwaitingBadgeClear);
        Assert.False(slotCase3.IsPendingElimination);
        Assert.True(slotCase3.IsEliminated);
    }

    [Fact]
    public async Task ManualBadgeMode_EarlyClickIsIgnored_AndHostBankerActionsReleaseTheBoard()
    {
        var ct = TestContext.Current.CancellationToken;
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        settings.BadgeRemovalMode = BadgeRemovalMode.ManualByHost;

        using var sound = new DealSoundService { IsEnabled = false };
        var engine = new DealGameEngine(sound);
        var audienceVm = new AudienceDisplayViewModel
        {
            RevealOpenSoundDelayMs = 10,
            RevealOverlayHoldMs = 200,
            OpeningIntroFadeOutMs = 0
        };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        hostVm.ContestantName = "Casey";
        hostVm.StartNewGame();
        hostVm.ReleaseOpeningScreenCommand.Execute(null);
        Assert.True(engine.SelectContestantCase(1));
        Assert.True(engine.InteractWithCase(2, suspenseMode: false));

        // Clicking while the case is still opening must not cut the reveal short
        Assert.False(audienceVm.ClearPendingBadgeNow());
        Assert.True(audienceVm.IsRevealAnimationVisible);

        await WaitUntilAsync(() => audienceVm.IsAwaitingBadgeClear, ct);
        Assert.True(audienceVm.IsAwaitingBadgeClear);

        // Manual Banker Call with a badge still lit must reach the TV immediately
        hostVm.TriggerBankerCallNowCommand.Execute(null);
        Assert.False(audienceVm.IsAwaitingBadgeClear);
        Assert.Equal(AudienceSceneMode.BankerCalling, audienceVm.EffectiveScene);

        hostVm.ShowBankerOfferCommand.Execute(null);
        Assert.Equal(AudienceSceneMode.BankerOffer, audienceVm.EffectiveScene);
    }

    [Fact]
    public void AiTelemetryService_WritesLiveJsonAsGameProgresses_PurgesFilesOlderThan30Days_AndCleansUpAfterAiRead()
    {
        string tempAiDir = Path.Combine(Path.GetTempPath(), $"dond_aidata_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempAiDir);

        try
        {
            var db = new DealDatabaseService(_dbPath);
            db.Initialize();
            var settings = db.LoadSettings();

            using var sound = new DealSoundService { IsEnabled = false };
            var engine = new DealGameEngine(sound);
            var audienceVm = new AudienceDisplayViewModel { OpeningIntroFadeOutMs = 0 };
            var aiService = new AiTelemetryService(tempAiDir);
            var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { }, aiTelemetry: aiService);

            // Seed a stale 35-day-old JSON file and verify automatic 30-day cleanup removes it on StartNewGame
            string expiredFile = Path.Combine(tempAiDir, "game_expired_old.json");
            File.WriteAllText(expiredFile, "{}");
            File.SetLastWriteTimeUtc(expiredFile, DateTime.UtcNow.AddDays(-35));

            string recentFile = Path.Combine(tempAiDir, "game_recent_keep.json");
            File.WriteAllText(recentFile, """{"SessionId":"recent_keep","IsCompleted":true,"Outcome":"DealAccepted"}""");
            File.SetLastWriteTimeUtc(recentFile, DateTime.UtcNow.AddDays(-5));

            var mulliganPreset = hostVm.AvailablePresets.First(p => p.Name.StartsWith("Mulligan", StringComparison.OrdinalIgnoreCase));
            hostVm.SelectedPreset = mulliganPreset;
            hostVm.ContestantName = "Patrick O'Malley";
            hostVm.StartNewGame();
            aiService.WaitForPendingWrites();

            // 1. Expired >30-day file is purged automatically; recent 5-day file and new live game JSON exist
            Assert.False(File.Exists(expiredFile));
            Assert.True(File.Exists(recentFile));

            string sessionFile = aiService.GetFilePathForSession(engine.TelemetrySessionId)!;
            Assert.EndsWith("-i.json", sessionFile);
            Assert.True(File.Exists(sessionFile));

            // 2. While game #1 is still InProgress, ReadAndConsumeForAi consumes completed games ONLY and leaves the live game untouched!
            var firstConsume = aiService.ReadAndConsumeForAi(includeInProgress: false);
            Assert.Single(firstConsume);
            Assert.Equal("recent_keep", firstConsume[0].SessionId);
            Assert.False(File.Exists(recentFile));
            Assert.True(File.Exists(sessionFile));

            // 3. Progress through personal case selection, case opening, Banker Offer (with host override), and Deal Accepted -> JSON updates live!
            Assert.True(engine.SelectContestantCase(1));
            for (int c = 2; c <= 7; c++)
            {
                Assert.True(engine.InteractWithCase(c, suspenseMode: false));
            }
            audienceVm.CancelCaseReveal();

            Assert.Equal(GamePhase.BankerCalling, engine.Phase);
            decimal suggested = engine.SuggestedBankerOffer ?? 0m;
            decimal customOffer = suggested + 12.50m;
            Assert.True(engine.PresentBankerOffer(customOffer));
            aiService.WaitForPendingWrites();

            var midGameDoc = JsonSerializer.Deserialize<AiGameTelemetryDocument>(File.ReadAllText(sessionFile));
            Assert.NotNull(midGameDoc);
            Assert.False(midGameDoc!.IsCompleted);
            Assert.Equal("Mulligan", midGameDoc.EffectiveBankerPersonality);
            Assert.True(midGameDoc.IsMulliganLocked);
            Assert.Equal(6, midGameDoc.CasesOpenedCount);
            Assert.Single(midGameDoc.OfferRounds);
            Assert.Equal(12.50m, midGameDoc.OfferRounds[0].HostOverrideDelta);

            // Accept the Deal -> game completes and updates JSON with FinalPayout & IsCompleted = true
            Assert.True(engine.AcceptDeal());
            aiService.WaitForPendingWrites();

            // 4. AI reads completed telemetry -> returns the completed game AND cleans up (deletes) the JSON file immediately!
            var secondConsume = aiService.ReadAndConsumeForAi(includeInProgress: false);
            var completedDoc = Assert.Single(secondConsume);
            Assert.Equal(engine.TelemetrySessionId, completedDoc.SessionId);
            Assert.True(completedDoc.IsCompleted);
            Assert.Equal(GameOutcome.DealAccepted, completedDoc.Outcome);
            Assert.Equal(customOffer, completedDoc.FinalPayout);
            Assert.Equal("DEAL", completedDoc.OfferRounds[0].Decision);

            // File is deleted right after AI read
            Assert.False(File.Exists(sessionFile));
            Assert.Empty(Directory.GetFiles(tempAiDir, "*.json"));
        }
        finally
        {
            try { if (Directory.Exists(tempAiDir)) Directory.Delete(tempAiDir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void DramaticProveoutOffers_BoostsWhatIfOffersOnlyWhenEnabledAndBigMoneyRemains_NeverAffectingLiveOffers()
    {
        // 1. Direct BankerEngine verification: Sara's Round 9 ($90 + $750 on $1,000 Mulligan board, EV = $420)
        decimal[] bigMoneyPair = [90m, 750m];
        var unboostedR9 = BankerEngine.CalculateOffer(bigMoneyPair, 26, 9, BankerPersonality.Mulligan, boardTopPrize: 1000m, applyDramaticProveoutBoost: false);
        var boostedR9 = BankerEngine.CalculateOffer(bigMoneyPair, 26, 9, BankerPersonality.Mulligan, boardTopPrize: 1000m, applyDramaticProveoutBoost: true);

        Assert.True(boostedR9.SuggestedOffer > unboostedR9.SuggestedOffer);
        Assert.True(boostedR9.SuggestedOffer <= 420m * 0.90m); // Never exceeds 90% of Expected Value
        Assert.True(boostedR9.SuggestedOffer < 750m);

        // When big money (<50% of $1,000 Top Prize) is already gone ($15 + $300), NO boost is applied even when enabled!
        decimal[] smallPair = [15m, 300m];
        var unboostedSmall = BankerEngine.CalculateOffer(smallPair, 26, 9, BankerPersonality.Mulligan, boardTopPrize: 1000m, applyDramaticProveoutBoost: false);
        var boostedSmall = BankerEngine.CalculateOffer(smallPair, 26, 9, BankerPersonality.Mulligan, boardTopPrize: 1000m, applyDramaticProveoutBoost: true);
        Assert.Equal(unboostedSmall.SuggestedOffer, boostedSmall.SuggestedOffer);

        // 2. End-to-end Settings toggle & DealGameEngine verification (real offers are NEVER boosted; Proveout respects toggle)
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        Assert.True(settings.DramaticProveoutOffers);

        using var sound = new DealSoundService { IsEnabled = false };
        var engine = new DealGameEngine(sound);
        var audienceVm = new AudienceDisplayViewModel { OpeningIntroFadeOutMs = 0 };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        var mulliganPreset = hostVm.AvailablePresets.First(p => p.Name.StartsWith("Mulligan", StringComparison.OrdinalIgnoreCase));
        var deterministicAmounts = mulliganPreset.Slots
            .OrderBy(s => s.Amount)
            .Select((s, idx) => (CaseNum: idx + 1, s.Amount))
            .ToDictionary(x => x.CaseNum, x => x.Amount); // Case #26 = $1,000, Case #25 = $750, Case #1 = $1

        // Run Game A with DramaticProveoutOffers = TRUE vs Game B with DramaticProveoutOffers = FALSE
        engine.StartNewGame(mulliganPreset, "Player A", "Host", "Mulligan's", BankerPersonality.Mulligan, deterministicAmounts);
        engine.DramaticProveoutOffers = true;
        Assert.True(engine.SelectContestantCase(1)); // $1 personal case; $1,000 stays in Case #26!
        for (int c = 2; c <= 7; c++) Assert.True(engine.InteractWithCase(c, suspenseMode: false));

        decimal liveOfferWhenTrue = engine.SuggestedBankerOffer ?? 0m;
        Assert.True(engine.PresentBankerOffer());
        Assert.True(engine.AcceptDeal());
        Assert.True(engine.StartProveout());
        for (int c = 8; c <= 12; c++) Assert.True(engine.InteractWithCase(c, suspenseMode: false)); // Completes Proveout Round 2 with $1,000 still alive
        decimal proveoutOfferWhenTrue = engine.CurrentBankerOffer ?? 0m;

        // Turn OFF DramaticProveoutOffers via SettingsViewModel and verify persistence + unboosted Proveout
        var settingsVm = new SettingsViewModel(db, settings, hostVm.ApplySettings, _ => { })
        {
            DramaticProveoutOffers = false
        };
        settingsVm.SaveSettingsCommand.Execute(null);
        Assert.False(db.LoadSettings().DramaticProveoutOffers);
        Assert.False(engine.DramaticProveoutOffers);

        engine.StartNewGame(mulliganPreset, "Player B", "Host", "Mulligan's", BankerPersonality.Mulligan, deterministicAmounts);
        engine.DramaticProveoutOffers = false;
        Assert.True(engine.SelectContestantCase(1));
        for (int c = 2; c <= 7; c++) Assert.True(engine.InteractWithCase(c, suspenseMode: false));

        decimal liveOfferWhenFalse = engine.SuggestedBankerOffer ?? 0m;
        // Real pre-Deal Round 1 offer is 100% identical!
        Assert.Equal(liveOfferWhenFalse, liveOfferWhenTrue);

        Assert.True(engine.PresentBankerOffer());
        Assert.True(engine.AcceptDeal());
        Assert.True(engine.StartProveout());
        for (int c = 8; c <= 12; c++) Assert.True(engine.InteractWithCase(c, suspenseMode: false));
        decimal proveoutOfferWhenFalse = engine.CurrentBankerOffer ?? 0m;

        Assert.True(proveoutOfferWhenTrue > proveoutOfferWhenFalse);
    }

    [Fact]
    public void HostConsole_ProveoutOfferStaysBoosted_StrayClicksIgnored_AndFinishedGameKeepsItsName()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        using var sound = new DealSoundService { IsEnabled = false };
        var engine = new DealGameEngine(sound);
        var audienceVm = new AudienceDisplayViewModel { OpeningIntroFadeOutMs = 0 };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, db.LoadSettings(), _ => { }, () => { });

        var preset = hostVm.AvailablePresets.First(p => p.Name.StartsWith("Mulligan", StringComparison.OrdinalIgnoreCase));
        var amounts = preset.Slots.OrderBy(s => s.Amount)
            .Select((s, idx) => (CaseNum: idx + 1, s.Amount))
            .ToDictionary(x => x.CaseNum, x => x.Amount);

        engine.StartNewGame(preset, "Sara", "Host", "Mulligan's", BankerPersonality.Mulligan, amounts);
        Assert.True(engine.SelectContestantCase(1));
        for (int c = 2; c <= 7; c++) Assert.True(engine.InteractWithCase(c, suspenseMode: false));
        Assert.True(engine.PresentBankerOffer());
        Assert.True(engine.AcceptDeal());

        hostVm.ContestantName = "Next Player";
        Assert.Equal("Sara", engine.ContestantName);
        hostVm.SaveGameNowCommand.Execute(null);
        Assert.Equal("Sara", engine.ContestantName);

        Assert.True(engine.StartProveout());
        decimal boosted = engine.SuggestedBankerOffer ?? 0m;
        hostVm.ShowProveoutOfferNowCommand.Execute(null);
        Assert.Equal(boosted, engine.CurrentBankerOffer);

        int round = engine.CurrentRound;
        Assert.False(engine.InteractWithCase(2, suspenseMode: false)); // already opened
        Assert.False(engine.InteractWithCase(1, suspenseMode: false)); // contestant's case
        Assert.Equal(GamePhase.ProveoutOffer, engine.Phase);
        Assert.Equal(round, engine.CurrentRound);
    }

    [Fact]
    public void SkipCaseReveal_StillPlaysTheBankerRingOwedByARoundEndingCase()
    {
        var sound = new RingCountingSound();
        var audienceVm = new AudienceDisplayViewModel();
        var args = new CaseRevealEventArgs(2, 5m, string.Empty, "$", PrizeTier.Low, false, false, TriggeredBankerCall: true);

        audienceVm.StartCaseReveal(args, sound);
        audienceVm.SkipCaseReveal(sound);
        audienceVm.SkipCaseReveal(sound);

        Assert.Equal(1, sound.Rings);
    }

    private sealed class RingCountingSound : IDealSoundService
    {
        public int Rings { get; private set; }
        public bool IsEnabled { get; set; }
        public bool IsBgmEnabled { get; set; }
        public double Volume { get; set; }
        public void PlayBankerRing() => Rings++;
        public void PlayCaseSelect() { }
        public void PlayCaseLatch() { }
        public void PlaySuspenseDrumroll() { }
        public void PlayLowReveal() { }
        public void PlayHighReveal() { }
        public void PlayTopPrizeEliminated() { }
        public void StopBankerRing() { }
        public void PlayOfferReveal() { }
        public void PlayDealAccepted() { }
        public void PlayNoDeal() { }
        public void PlayGrandWinner() { }
        public void PlayOpeningIntro() { }
        public void FadeOutOpeningIntro(int durationMs = 1150) { }
        public void StopOpeningIntro() { }
        public void PlayChooseCase() { }
        public void StopChooseCase() { }
        public void SyncGameAudioState(GamePhase phase, AudienceSceneMode effectiveScene, bool isOpeningIntroVisible) { }
        public void StopAll() { }
        public void Dispose() { }
    }

    [Theory]
    [InlineData(154.37, 0, 1, 1000, 154.37)]
    [InlineData(154.37, 5, 1, 1000, 155)]
    [InlineData(2, 5, 1, 1000, 5)]
    [InlineData(7, 5, 7, 1000, 10)]
    [InlineData(0.40, 5, 0.01, 1, 0.40)]
    public void RoundToStep_StaysWithinTheRemainingCases(double amount, int step, double min, double max, double expected)
    {
        Assert.Equal((decimal)expected, BankerEngine.RoundToStep((decimal)amount, step, (decimal)min, (decimal)max));
    }

    [Fact]
    public void EarlyBankerCall_ResumesTheRound_AndAiDataAndReportBehave()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var preset = db.GetAllPresets().First(p => p.CaseCount == 26);
        var engine = new DealGameEngine { OfferRoundingStep = 5 };
        engine.StartNewGame(preset, "Sara", "Host", "Venue");
        Assert.True(engine.SelectContestantCase(1));
        Assert.True(engine.InteractWithCase(2, suspenseMode: false));
        int owed = engine.CasesRemainingToOpenThisRound;

        Assert.True(engine.TriggerBankerCallNow());
        Assert.True(engine.PresentBankerOffer());
        Assert.True(engine.RejectDeal());
        Assert.Equal(1, engine.CurrentRound);
        Assert.Equal(owed, engine.CasesRemainingToOpenThisRound);

        Assert.True(engine.TriggerBankerCallNow());
        Assert.True(engine.PresentBankerOffer());
        Assert.True(engine.AcceptDeal());
        Assert.True(engine.StartProveout());

        var open = AiTelemetryService.BuildDocument(engine.CreateSnapshot());
        Assert.False(open.IsCompleted);
        var closed = AiTelemetryService.BuildDocument(engine.CreateSnapshot(), isFinal: true);
        Assert.True(closed.IsCompleted);
        Assert.DoesNotContain("Sara", JsonSerializer.Serialize(closed));

        string report = BankerReport.Build([engine.CreateSnapshot()]);
        Assert.Contains("1 finished game", report);
        Assert.Contains("Round 1: 2 offers", report);
    }

    [Fact]
    public void StartNewGame_RequiresNonBlankContestantName_AndEnablesOnceNameIsEntered()
    {
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        using var sound = new DealSoundService { IsEnabled = false };
        var engine = new DealGameEngine(sound);
        var audienceVm = new AudienceDisplayViewModel { OpeningIntroFadeOutMs = 0 };
        string lastNotification = string.Empty;
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, msg => lastNotification = msg, () => { });

        // 1. Blank and whitespace ContestantName disables StartNewGameCommand and blocks StartNewGame() / LaunchWithPreset()
        Assert.False(hostVm.HasContestantName);
        Assert.False(hostVm.StartNewGameCommand.CanExecute(null));

        hostVm.StartNewGame();
        Assert.Equal(GamePhase.Ready, engine.Phase);
        Assert.Empty(engine.Cases);
        Assert.Contains("Contestant Name", lastNotification, StringComparison.OrdinalIgnoreCase);

        hostVm.ContestantName = "   ";
        Assert.False(hostVm.HasContestantName);
        Assert.False(hostVm.StartNewGameCommand.CanExecute(null));
        var blitzPreset = hostVm.AvailablePresets.First(p => p.CaseCount == 16);
        hostVm.LaunchWithPreset(blitzPreset);
        Assert.Equal(blitzPreset.Id, hostVm.SelectedPreset?.Id);
        Assert.Equal(GamePhase.Ready, engine.Phase);
        Assert.Empty(engine.Cases);
        Assert.Contains("Contestant Name", lastNotification, StringComparison.OrdinalIgnoreCase);

        // 2. Entering a ContestantName enables StartNewGameCommand and starts the game cleanly
        hostVm.ContestantName = "sara mcgillicuddy";
        Assert.True(hostVm.HasContestantName);
        Assert.True(hostVm.StartNewGameCommand.CanExecute(null));

        hostVm.StartNewGameCommand.Execute(null);
        Assert.Equal(GamePhase.SelectContestantCase, engine.Phase);
        Assert.Equal(16, engine.Cases.Count);
        Assert.Equal("Sara McGillicuddy", engine.ContestantName);
    }

    [Fact]
    public async Task FinalTwo_OpensContestantsChoiceFirst_HidesLeftoverButtonUntilOpened_AndRevealsLastRemainingCase()
    {
        var ct = TestContext.Current.CancellationToken;
        var db = new DealDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        using var sound = new DealSoundService { IsEnabled = false };
        var engine = new DealGameEngine(sound);
        var audienceVm = new AudienceDisplayViewModel
        {
            RevealOpenSoundDelayMs = 10,
            RevealOverlayHoldMs = 25,
            BadgeClearDelayMs = 25,
            PostBadgeClearSceneHoldMs = 15,
            OpeningIntroFadeOutMs = 0
        };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        var preset = hostVm.AvailablePresets.First(p => p.CaseCount == 16);
        var manualMap = preset.Slots
            .OrderBy(s => s.Amount)
            .Select((s, idx) => (CaseNum: idx + 1, s.Amount))
            .ToDictionary(x => x.CaseNum, x => x.Amount); // Case #1 = $1, Case #16 = $500

        // --- Scenario A: Contestant KEEPS their personal Case #1 ($1), leaving Case #16 ($500) on stage ---
        hostVm.ContestantName = "Alex";
        engine.StartNewGame(preset, "Alex", "Host", "Venue", BankerPersonality.Classic, manualMap);
        Assert.True(engine.SelectContestantCase(1));

        for (int c = 2; c <= 15; c++)
        {
            Assert.True(engine.InteractWithCase(c, suspenseMode: false));
            audienceVm.CancelCaseReveal();
            if (engine.Phase == GamePhase.BankerCalling)
            {
                Assert.True(engine.PresentBankerOffer());
                Assert.True(engine.RejectDeal(allowSwapAtFinalTwo: true));
            }
        }

        Assert.Equal(GamePhase.FinalTwoDecision, engine.Phase);
        Assert.Equal(2, engine.UnopenedCasesCount);
        Assert.False(hostVm.CanRevealRemainingFinalCase);

        // Contestant chooses KEEP Case #1 -> Case #1 opens now; Case #16 stays sealed; button stays HIDDEN during Case #1's reveal!
        hostVm.KeepContestantCaseCommand.Execute(null);
        Assert.Equal(GamePhase.GameOver, engine.Phase);
        Assert.Equal(GameOutcome.NoDealKeptCase, engine.Outcome);
        Assert.Equal(1m, engine.FinalPayout);
        Assert.True(engine.Cases.First(c => c.CaseNumber == 1).IsOpened);
        Assert.False(engine.Cases.First(c => c.CaseNumber == 16).IsOpened);

        // Button MUST NOT be shown while the contestant's chosen case is still opening / clearing its badge!
        Assert.True(audienceVm.IsRevealAnimationVisible || audienceVm.IsAwaitingBadgeClear);
        Assert.False(hostVm.CanRevealRemainingFinalCase);
        Assert.False(hostVm.CanRevealContestantCase);
        // Audience FinalResult subtext must NOT leak $500 while Case #16 is still sealed
        Assert.DoesNotContain("$500", audienceVm.ResultSubtext);

        // Wait until Case #1's reveal finishes -> NOW the button to open Case #16 appears!
        await WaitUntilAsync(() => !audienceVm.IsCaseRevealSequenceActive && hostVm.CanRevealRemainingFinalCase, ct);
        Assert.True(hostVm.CanRevealRemainingFinalCase);
        Assert.Contains("#16", hostVm.RevealRemainingFinalCaseButtonText);

        // Host clicks the button to open the last remaining Case #16
        hostVm.RevealRemainingFinalCaseCommand.Execute(null);
        Assert.False(hostVm.CanRevealRemainingFinalCase);
        Assert.True(engine.Cases.First(c => c.CaseNumber == 16).IsOpened);
        Assert.Equal(0, engine.UnopenedCasesCount);
        Assert.Equal(1m, engine.FinalPayout); // Contestant payout stays locked at $1

        await WaitUntilAsync(() => !audienceVm.IsCaseRevealSequenceActive, ct);
        Assert.Contains("$500", audienceVm.ResultSubtext);

        // --- Scenario B: Undo back to Final Two and test SWAPPING to Case #16 ($500), leaving Case #1 ($1) sealed ---
        Assert.True(engine.Undo()); // undo leftover case #16 reveal
        Assert.True(engine.Undo()); // undo Keep decision -> back at FinalTwoDecision
        Assert.Equal(GamePhase.FinalTwoDecision, engine.Phase);
        Assert.False(hostVm.CanRevealRemainingFinalCase);

        hostVm.SwapToOtherCaseCommand.Execute(null);
        Assert.Equal(GamePhase.GameOver, engine.Phase);
        Assert.Equal(GameOutcome.NoDealSwappedCase, engine.Outcome);
        Assert.Equal(500m, engine.FinalPayout);
        Assert.True(engine.Cases.First(c => c.CaseNumber == 16).IsOpened);
        Assert.False(engine.Cases.First(c => c.CaseNumber == 1).IsOpened); // Original Case #1 stays sealed!

        // Button stays hidden while Case #16 (the contestant's swapped-into choice) is opening, and $1 is not leaked
        Assert.False(hostVm.CanRevealRemainingFinalCase);
        Assert.False(hostVm.CanRevealContestantCase);
        Assert.DoesNotContain("$1.", audienceVm.ResultSubtext);
        Assert.Contains("still sealed", audienceVm.ResultSubtext, StringComparison.OrdinalIgnoreCase);

        await WaitUntilAsync(() => !audienceVm.IsCaseRevealSequenceActive && hostVm.CanRevealRemainingFinalCase, ct);
        Assert.True(hostVm.CanRevealRemainingFinalCase);
        Assert.Contains("#1", hostVm.RevealRemainingFinalCaseButtonText);

        // Also verify clicking the remaining sealed briefcase tile (#1) directly opens it once enabled
        var case1Tile = hostVm.Cases.First(c => c.CaseNumber == 1);
        hostVm.ClickBriefcaseCommand.Execute(case1Tile);
        Assert.True(engine.Cases.First(c => c.CaseNumber == 1).IsOpened);
        Assert.Equal(0, engine.UnopenedCasesCount);
        Assert.False(hostVm.CanRevealRemainingFinalCase);
        Assert.Equal(500m, engine.FinalPayout);
    }

    private static async Task WaitUntilAsync(Func<bool> condition, CancellationToken ct)
    {
        for (int i = 0; i < 500 && !condition(); i++)
        {
            await Task.Delay(10, ct);
        }
        Assert.True(condition(), "Timed out waiting for the reveal timeline.");
    }
}
