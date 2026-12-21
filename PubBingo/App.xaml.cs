// Edited on Dec 20, 2026 @ 11:44:00 -> Populate host Quick Card Verifier with mobile winner's verified numbers
using System.Windows;
using Lyracist.Shared;
using PubBingo.Services;
using PubBingo.ViewModels;

namespace PubBingo;

public partial class App : System.Windows.Application
{
    private BingoSoundService? _sound;
    private BingoDisplayManager? _displayManager;
    private BingoWebServerService? _webServer;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Globals.LogAppStart("PubBingo");
        TextBoxSelectionHelper.EnableGlobalSelectAllOnFocus();

        var db = new PubBingoDatabaseService();
        db.Initialize();
        var settings = db.LoadSettings();

        var engine = new BingoGameEngine();
        _sound = new BingoSoundService();
        _sound.Warmup();
        var audienceVm = new AudienceDisplayViewModel();
        _displayManager = new BingoDisplayManager(audienceVm);

        MainViewModel? mainVm = null;
        void Notify(string msg) => mainVm?.Notify(msg);

        HistoryViewModel? historyVm = null;
        var hostVm = new GameHostViewModel(engine, db, _sound, audienceVm, settings, Notify, () => historyVm?.Refresh());
        hostVm.Confirm = msg => System.Windows.MessageBox.Show(msg, "Pub Bingo", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

        var patternVm = new PatternLibraryViewModel(db, pattern =>
        {
            hostVm.LoadPatternIntoGame(pattern);
            mainVm?.NavigateToHost();
        }, Notify);

        var displayVm = new DisplayViewModel(_displayManager, db, settings, Notify);
        _webServer = new BingoWebServerService(engine, () => hostVm.PrizeText, () => settings.VenueName)
        {
            Log = BingoServerLog.Append,
            SessionStorePath = System.IO.Path.Combine(Globals.DataDir, "pubbingo_players.json")
        };
        var mobilePlayersVm = new MobilePlayersViewModel(_webServer, Notify, (winnerName, winningNumbers) =>
        {
            hostVm.WinnerNameInput = winnerName;
            hostVm.VerifyNumbersInput = string.Join(", ", winningNumbers);
            if (!engine.IsGameOver && !engine.IsBingoClaimed && engine.CalledCount > 0)
            {
                hostVm.HoldBingoClaim();
            }
        }, (running, url, qr) => audienceVm.SetMobileQrInfo(running, url, qr), () =>
        {
            hostVm.StopAutoCall();
            bool advanceNumber = engine.CalledCount > 0 || engine.IsGameOver;
            engine.StartNewGame(hostVm.SelectedPattern, incrementGameNumber: advanceNumber);
            hostVm.WinnerNameInput = string.Empty;
            hostVm.VerifyNumbersInput = string.Empty;
            audienceVm.SyncFromEngine(engine, settings);
            hostVm.StartNewGame();
        }, () => engine.CalledCount == 0 || engine.IsGameOver || System.Windows.MessageBox.Show(
            "A game is in progress. Deal fresh cards and clear the board?", "Deal Fresh Cards",
            System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes,
        _ => _sound?.PlayNearWinAlert(),
        text => audienceVm.NearWinText = text,
        new WindowsBingoFirewallService(),
        () => System.Windows.MessageBox.Show(
            "This adds a Windows Firewall rule that lets phones on your network reach Pub Bingo (TCP ports 5075-5094, all network profiles).\n\nWindows will ask for administrator permission. Continue?",
            "Allow Pub Bingo through Firewall",
            System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Question) == System.Windows.MessageBoxResult.Yes);
        hostVm.OnBallCommitted = () =>
        {
            if (engine.IsGameOver || engine.IsBingoClaimed || _webServer == null) return;
            var winner = _webServer.GetPlayersSnapshot().FirstOrDefault(p => p.IsVerifiedWinner);
            if (winner != null)
            {
                var winningNumbers = winner.WinningLineIndices
                    .Where(idx => idx >= 0 && idx < winner.CardNumbers.Length && winner.CardNumbers[idx] > 0)
                    .Select(idx => winner.CardNumbers[idx])
                    .Distinct()
                    .OrderBy(n => n)
                    .ToList();
                hostVm.WinnerNameInput = winner.DisplayName;
                hostVm.VerifyNumbersInput = string.Join(", ", winningNumbers);
                hostVm.HoldBingoClaim();
                Notify($"🚨 BINGO! {winner.DisplayName} has a winning card — drawing locked until verified or marked invalid.");
            }
        };
        historyVm = new HistoryViewModel(db, Notify);
        var settingsVm = new SettingsViewModel(db, settings, updated => hostVm.ApplySettings(updated), Notify);
        var helpVm = new HelpViewModel();
        var aboutVm = new AboutViewModel();

        mainVm = new MainViewModel(_displayManager, settings, hostVm, patternVm, mobilePlayersVm, displayVm, historyVm, settingsVm, helpVm, aboutVm);

        var mainWindow = new Views.MainWindow { DataContext = mainVm };
        MainWindow = mainWindow;
        mainWindow.Show();

        if (settings.AutoOpenAudienceDisplay)
        {
            _displayManager.OpenSelectedMonitors(settings.SelectedMonitorDeviceNames);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _webServer?.Dispose();
        _displayManager?.Dispose();
        _sound?.Dispose();
        base.OnExit(e);
    }
}
