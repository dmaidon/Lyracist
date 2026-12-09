// Edited on Dec 8, 2026 @ 20:56:00 -> Verify 1,099 built-in surveys, uniqueness, incremental DB seeding, and portable audio cue resolution
using System.IO;
using FamilyFeud.Models;
using FamilyFeud.Services;
using FamilyFeud.ViewModels;

namespace FamilyFeud.Tests;

public sealed class FamilyFeudTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _dbPath;

    public FamilyFeudTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"FamilyFeudTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _dbPath = Path.Combine(_tempDir, "test_familyfeud.db");
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true); } catch { }
    }

    [Fact]
    public void Database_SeedsOver420RegularSurveysAcross11Categories_IncludingClassicFunnyKidsAndAdultsOnly()
    {
        var db = new FamilyFeudDatabaseService(_dbPath);
        db.Initialize();

        var allRegularSurveys = db.GetSurveys(includeAdultOnly: true, includeSuddenDeath: false);
        Assert.True(allRegularSurveys.Count >= 1050, $"Expected >= 1050 regular surveys, got {allRegularSurveys.Count}");

        var allWithSuddenDeath = db.GetSurveys(includeAdultOnly: true, includeSuddenDeath: true);
        Assert.True(allWithSuddenDeath.Count >= 1095, $"Expected >= 1095 total surveys, got {allWithSuddenDeath.Count}");

        // Verify zero duplicate question strings across all built-in surveys
        var distinctQuestions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in allWithSuddenDeath)
        {
            Assert.True(distinctQuestions.Add(s.Question.Trim()), $"Duplicate built-in question detected: {s.Question}");
        }

        var allCategories = db.GetCategories(includeAdultOnly: true);
        Assert.Equal(11, allCategories.Count);
        Assert.Contains(SurveySeedData.CategoryClassicTv, allCategories);
        Assert.Contains(SurveySeedData.CategoryFunny, allCategories);
        Assert.Contains(SurveySeedData.CategoryKids, allCategories);
        Assert.Contains(SurveySeedData.CategoryAdultsOnly, allCategories);

        var familyCategories = db.GetCategories(includeAdultOnly: false);
        Assert.Equal(10, familyCategories.Count);
        Assert.DoesNotContain(SurveySeedData.CategoryAdultsOnly, familyCategories);

        var adultSurveys = db.GetSurveys(SurveySeedData.CategoryAdultsOnly, includeAdultOnly: true);
        Assert.True(adultSurveys.Count >= 65);
        Assert.All(adultSurveys, s => Assert.True(s.IsAdultOnly));

        // Verify incremental seeding: if a built-in survey was missing from an older DB, Initialize() restores it without duplicating others
        int countBefore = allWithSuddenDeath.Count;
        db.DeleteSurvey(allRegularSurveys[0].Id);
        Assert.Equal(countBefore - 1, db.GetSurveys(includeAdultOnly: true, includeSuddenDeath: true).Count);
        db.Initialize();
        Assert.Equal(countBefore, db.GetSurveys(includeAdultOnly: true, includeSuddenDeath: true).Count);
    }

    [Fact]
    public void GameEngine_RevealsAnswers_AppliesMultiplier_TracksStrikes_AndSupportsUndo()
    {
        var db = new FamilyFeudDatabaseService(_dbPath);
        db.Initialize();
        var survey = db.GetRandomSurvey(SurveySeedData.CategoryEveryday, includeAdultOnly: false);
        Assert.NotNull(survey);

        var engine = new FeudGameEngine();
        engine.StartNewGame("Team Alpha", "Team Beta");
        engine.LoadSurvey(survey!, overrideMultiplier: 2);

        var topAnswer = survey!.Answers.First();
        Assert.True(engine.RevealAnswer(topAnswer.Rank));
        Assert.Equal(topAnswer.Points * 2, engine.RoundBank);

        Assert.Equal(1, engine.AddStrike());
        Assert.Equal(2, engine.AddStrike());
        Assert.True(engine.Undo());
        Assert.Equal(1, engine.Strikes);

        engine.AwardBankToTeam(1);
        Assert.Equal(topAnswer.Points * 2, engine.Team1Score);
        Assert.Equal(0, engine.RoundBank);
    }

    [Fact]
    public void SoundService_ResolvesBundledYesDingMp3_ForAnswerReveal()
    {
        if (!UriParser.IsKnownScheme("pack"))
        {
            _ = System.IO.Packaging.PackUriHelper.UriSchemePack;
        }

        string emptySoundsDir = Path.Combine(_tempDir, "EmptySounds");
        using var sound = new FeudSoundService(emptySoundsDir);
        string resolved = sound.ResolveCueFilePath("yes_ding", [(1046.5, 110, 0.45)]);
        Assert.True(
            resolved.EndsWith("yes_ding.mp3", StringComparison.OrdinalIgnoreCase) ||
            resolved.EndsWith("yes_ding_synth.wav", StringComparison.OrdinalIgnoreCase),
            $"Unexpected yes_ding path: {resolved}");
        Assert.True(File.Exists(resolved));
        Assert.True(new FileInfo(resolved).Length > 1000);

        string resolvedBuzzer = sound.ResolveCueFilePath("buzzer", [(130.0, 420, 0.55)]);
        Assert.True(
            resolvedBuzzer.EndsWith("buzzer.mp3", StringComparison.OrdinalIgnoreCase) ||
            resolvedBuzzer.EndsWith("buzzer_synth.wav", StringComparison.OrdinalIgnoreCase),
            $"Unexpected buzzer path: {resolvedBuzzer}");
        Assert.True(File.Exists(resolvedBuzzer));
        Assert.True(new FileInfo(resolvedBuzzer).Length > 1000);

        string resolvedTheme = sound.ResolveCueFilePath("family_feud_theme", [(523.25, 160, 0.45)]);
        Assert.True(
            resolvedTheme.EndsWith("family_feud_theme.mp3", StringComparison.OrdinalIgnoreCase) ||
            resolvedTheme.EndsWith("family_feud_theme_synth.wav", StringComparison.OrdinalIgnoreCase),
            $"Unexpected family_feud_theme path: {resolvedTheme}");
        Assert.True(File.Exists(resolvedTheme));
        Assert.True(new FileInfo(resolvedTheme).Length > 1000);
    }

    [Fact]
    public void AnswerCountdownTimer_Supports3_5_10_15Seconds_ShowsOnAudience_AndStopsOnReveal()
    {
        var db = new FamilyFeudDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        var engine = new FeudGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new FeudSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        // Verify all 4 duration options (3, 5, 10, 15) can be selected and persisted
        foreach (int sec in new[] { 3, 5, 10, 15 })
        {
            hostVm.SelectTimerDurationCommand.Execute(sec.ToString());
            Assert.Equal(sec, hostVm.SelectedTimerSeconds);
            Assert.Equal(sec, db.LoadSettings().AnswerTimerSeconds);
        }

        // Start 10s timer -> visible on Audience Screen, not urgent yet
        hostVm.SelectTimerDurationCommand.Execute("10");
        hostVm.ToggleAnswerTimerCommand.Execute(null);
        Assert.True(audienceVm.IsCountdownVisible);
        Assert.True(audienceVm.IsCountdownRunning);
        Assert.False(audienceVm.IsCountdownUrgent);
        Assert.Equal("10", audienceVm.CountdownDisplayText);

        // Drop to 3s -> becomes urgent; drop to 0s -> displays TIME'S UP!
        audienceVm.UpdateCountdownRemaining(2.8);
        Assert.True(audienceVm.IsCountdownUrgent);
        Assert.Equal("3", audienceVm.CountdownDisplayText);

        audienceVm.UpdateCountdownRemaining(0);
        Assert.False(audienceVm.IsCountdownRunning);
        Assert.True(audienceVm.IsCountdownExpired);
        Assert.Equal("TIME'S UP!", audienceVm.CountdownDisplayText);

        // Start 5s timer during a survey, then reveal an answer -> timer automatically stops and hides
        hostVm.NextRandomSurveyCommand.Execute(null);
        hostVm.SelectTimerDurationCommand.Execute("5");
        hostVm.ToggleAnswerTimerCommand.Execute(null);
        Assert.True(audienceVm.IsCountdownVisible);

        hostVm.RevealAnswerCommand.Execute(hostVm.CurrentAnswers.First());
        Assert.False(audienceVm.IsCountdownVisible);
        Assert.False(audienceVm.IsCountdownRunning);
    }

    [Fact]
    public void SuddenDeath_HasSingleAnswer_NeverAppearsInNormalPlay_AndCanOnlyBeUsedInTieGame()
    {
        var db = new FamilyFeudDatabaseService(_dbPath);
        db.Initialize();

        // 1. Sudden Death pool has >= 40 single-answer surveys and never leaks into normal GetRandomSurvey
        var suddenDeathPool = db.GetSurveys(SurveySeedData.CategorySuddenDeath, includeAdultOnly: true, includeSuddenDeath: true);
        Assert.True(suddenDeathPool.Count >= 40);
        Assert.All(suddenDeathPool, s =>
        {
            Assert.True(s.IsSuddenDeath);
            Assert.Single(s.Answers);
        });

        var normalPool = db.GetSurveys(includeAdultOnly: true, includeSuddenDeath: false);
        Assert.DoesNotContain(normalPool, s => s.IsSuddenDeath);
        for (int i = 0; i < 25; i++)
        {
            var rnd = db.GetRandomSurvey("All Categories", includeAdultOnly: true);
            Assert.NotNull(rnd);
            Assert.False(rnd!.IsSuddenDeath);
            Assert.True(rnd.Answers.Count >= 2);
        }

        // 2. Sudden Death is disabled at start (0-0 before play) and when scores are unequal
        var settings = db.LoadSettings();
        var engine = new FeudGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new FeudSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { });

        Assert.False(hostVm.CanStartSuddenDeath);
        Assert.False(hostVm.StartSuddenDeathCommand.CanExecute(null));
        Assert.False(engine.LoadSuddenDeath(suddenDeathPool[0]));

        hostVm.NextRandomSurveyCommand.Execute(null);
        hostVm.RevealAnswerCommand.Execute(hostVm.CurrentAnswers.First());
        hostVm.AwardTeam1Command.Execute(null);
        Assert.True(engine.Team1Score > 0);
        Assert.Equal(0, engine.Team2Score);
        Assert.False(hostVm.CanStartSuddenDeath);
        Assert.False(engine.LoadSuddenDeath(suddenDeathPool[0]));

        // 3. Tie the score -> Sudden Death unlocks, deals a 1-answer 3x survey, and switches Audience Screen to Sudden Death board
        engine.SetScores(300, 300);
        hostVm.ClearStrikesCommand.Execute(null); // refresh VM state
        Assert.True(engine.IsTieGame);
        Assert.True(hostVm.CanStartSuddenDeath);
        Assert.True(hostVm.StartSuddenDeathCommand.CanExecute(null));

        hostVm.StartSuddenDeathCommand.Execute(null);
        Assert.NotNull(engine.CurrentSurvey);
        Assert.True(engine.CurrentSurvey!.IsSuddenDeath);
        Assert.Single(engine.CurrentSurvey.Answers);
        Assert.Equal(3, engine.RoundMultiplier);
        Assert.True(audienceVm.IsSuddenDeathRound);
        Assert.False(audienceVm.IsNormalRound);

        // Reveal the single #1 answer and award to Family 2 -> breaks the tie!
        int pts = hostVm.CurrentAnswers.Single().Points;
        hostVm.RevealAnswerCommand.Execute(hostVm.CurrentAnswers.Single());
        Assert.True(audienceVm.IsSuddenDeathRevealed);
        Assert.Equal(pts * 3, engine.RoundBank);

        hostVm.AwardTeam2Command.Execute(null);
        Assert.Equal(300 + (pts * 3), engine.Team2Score);
        Assert.True(engine.IsGameOver);
        Assert.False(hostVm.CanStartSuddenDeath);
    }

    [Fact]
    public void RegularGame_Reaching300Points_AutomaticallyWinsSavesHistory_AndSupportsUndo()
    {
        var db = new FamilyFeudDatabaseService(_dbPath);
        db.Initialize();
        var settings = db.LoadSettings();
        var engine = new FeudGameEngine();
        var audienceVm = new AudienceDisplayViewModel();
        using var sound = new FeudSoundService { IsEnabled = false };
        var hostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, _ => { }, () => { })
        {
            Team1Name = "McGillicuddys",
            Team2Name = "O'Malleys"
        };

        // Below 300 points -> game continues
        engine.SetScores(260, 190);
        hostVm.NextRandomSurveyCommand.Execute(null);
        var topAns = hostVm.CurrentAnswers.First(); // >= 28 pts
        hostVm.SetMultiplierCommand.Execute("2");
        hostVm.RevealAnswerCommand.Execute(topAns);

        // Awarding bank pushes Family 1 past 300 -> instant automatic win & history save!
        hostVm.AwardTeam1Command.Execute(null);
        Assert.True(engine.Team1Score >= 300);
        Assert.True(engine.IsGameOver);
        Assert.True(hostVm.IsGameOver);
        Assert.True(audienceVm.IsGameOver);
        Assert.True(audienceVm.IsTeam1Winner);
        Assert.Equal("McGillicuddys", engine.WinnerName);
        Assert.False(hostVm.NextRandomSurveyCommand.CanExecute(null));
        Assert.Single(db.GetGameHistory());

        // Host can still reveal remaining answers on the final board after the 300-point win!
        if (hostVm.CurrentAnswers.Any(a => !a.IsRevealed))
        {
            int scoreBefore = engine.Team1Score;
            hostVm.RevealRemainingCommand.Execute(null);
            Assert.All(hostVm.CurrentAnswers, a => Assert.True(a.IsRevealed));
            Assert.Equal(scoreBefore, engine.Team1Score);
        }
    }

    [Fact]
    public void Engine_GameFormat_ControlsMultiplierSchedule_AndLocksMidGame()
    {
        var s = new FamilyFeud.Models.FeudSurvey { Category = "T", Question = "Q", Answers = [new() { Rank = 1, AnswerText = "A", Points = 30 }, new() { Rank = 2, AnswerText = "B", Points = 20 }] };
        Assert.Equal(FamilyFeud.Models.FeudGameFormat.ThreeOneX, new FeudGameEngine().Format); // default

        var e = new FeudGameEngine();
        Assert.True(e.SetFormat(FamilyFeud.Models.FeudGameFormat.TwoOneX));
        int[] expected = [1, 1, 2, 3];
        for (int i = 0; i < 4; i++)
        {
            e.LoadSurvey(s);
            Assert.Equal(expected[i], e.RoundMultiplier);
            Assert.False(e.SetFormat(FamilyFeud.Models.FeudGameFormat.ThreeOneX)); // locked mid-game
            e.RevealAnswer(1);
            e.AwardBankToTeam(i % 2 == 0 ? 1 : 2);
        }
        Assert.True(e.IsTieGame); // 3x round done, nobody at 300 -> Sudden Death
    }

    [Fact]
    public void Engine_SuddenDeathOnlyAfterRound5_AndWinnerTakesGame()
    {
        var e = new FeudGameEngine();
        var s = new FamilyFeud.Models.FeudSurvey { Category = "T", Question = "Q", Answers = [new() { Rank = 1, AnswerText = "A", Points = 30 }, new() { Rank = 2, AnswerText = "B", Points = 20 }] };
        var sd = new FamilyFeud.Models.FeudSurvey { Category = "SD", Question = "SDQ", IsSuddenDeath = true, Answers = [new() { Rank = 1, AnswerText = "A", Points = 40 }] };
        int[] expected = [1, 1, 1, 2, 3];
        for (int i = 0; i < 5; i++)
        {
            Assert.False(e.LoadSuddenDeath(sd));
            e.LoadSurvey(s);
            Assert.Equal(expected[i], e.RoundMultiplier);
            e.RevealAnswer(1);
            e.AwardBankToTeam(i % 2 == 0 ? 1 : 2);
        }
        Assert.False(e.IsGameOver);
        Assert.True(e.IsTieGame);
        Assert.True(e.LoadSuddenDeath(sd));
        e.RevealAnswer(1);
        Assert.True(e.AwardBankToTeam(2)); // team 1 leads on score, but SD winner takes the game
        Assert.True(e.IsGameOver);
        Assert.Equal(2, e.WinnerTeam);
        Assert.False(e.IsTieGame); // single winner-take-all game, no second Sudden Death
    }

    [Fact]
    public void Engine_MidGameTieIsNotATie_MultiplierCannotInflateBank_AndAwardOnlyOnce()
    {
        var e = new FeudGameEngine();
        var survey = new FamilyFeud.Models.FeudSurvey
        {
            Category = "T", Question = "Q",
            Answers = [new() { Rank = 1, AnswerText = "A", Points = 30 }, new() { Rank = 2, AnswerText = "B", Points = 20 }]
        };
        e.LoadSurvey(survey);
        Assert.False(e.IsTieGame); // 0-0 in round 1
        e.SetScores(100, 100);
        Assert.False(e.IsTieGame); // mid-game tie

        e.RevealAnswer(1);
        e.RevealAllRemainingWithoutPoints();
        e.SetMultiplier(3);
        Assert.Equal(90, e.RoundBank); // only the guessed answer, not the unguessed one

        e.AwardBankToTeam(1);
        Assert.Equal(190, e.Team1Score);
        e.SetMultiplier(2);
        Assert.Equal(0, e.RoundBank);
        Assert.False(e.AwardBankToTeam(1));
        Assert.Equal(190, e.Team1Score);

        e.Undo(); e.Undo();
        Assert.Equal(100, e.Team1Score);
    }
}
