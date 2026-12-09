// Edited on Dec 9, 2026 @ 12:40:00 -> Use TextBoxSelectionHelper.EnableGlobalSelectAllOnFocus on startup
using System.Windows;
using Lyracist.Shared;
using PubBingo.Services;
using PubBingo.ViewModels;

namespace PubBingo;

public partial class App : System.Windows.Application
{
    private BingoSoundService? _sound;
    private BingoDisplayManager? _displayManager;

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
        historyVm = new HistoryViewModel(db, Notify);
        var settingsVm = new SettingsViewModel(db, settings, updated => hostVm.ApplySettings(updated), Notify);
        var helpVm = new HelpViewModel();
        var aboutVm = new AboutViewModel();

        mainVm = new MainViewModel(_displayManager, settings, hostVm, patternVm, displayVm, historyVm, settingsVm, helpVm, aboutVm);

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
        _displayManager?.Dispose();
        _sound?.Dispose();
        base.OnExit(e);
    }
}
