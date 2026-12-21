// Edited on Dec 20, 2026 @ 12:30:00 -> Instantiate TeamSelectionViewModel and pass to MainViewModel
using System.Windows;
using FamilyFeud.Services;
using FamilyFeud.ViewModels;
using FamilyFeud.Views;
using Lyracist.Shared;

namespace FamilyFeud;

public partial class App : System.Windows.Application
{
    private FeudSoundService? _sound;
    private FeudDisplayManager? _displayManager;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Globals.LogAppStart("FamilyFeud");

        var db = new FamilyFeudDatabaseService();
        db.Initialize();
        var settings = db.LoadSettings();

        var engine = new FeudGameEngine();
        _sound = new FeudSoundService();
        _sound.Warmup();
        var audienceVm = new AudienceDisplayViewModel();
        _displayManager = new FeudDisplayManager(audienceVm);

        MainViewModel? mainVm = null;
        void Notify(string msg) => mainVm?.Notify(msg);

        HistoryViewModel? historyVm = null;
        var hostVm = new GameHostViewModel(engine, db, _sound, audienceVm, settings, Notify, () => historyVm?.Refresh());
        hostVm.Confirm = msg => System.Windows.MessageBox.Show(msg, "Family Feud", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
        var surveyBankVm = new SurveyBankViewModel(db, survey =>
        {
            hostVm.LoadSurveyIntoGame(survey);
            mainVm?.NavigateToHost();
        }, Notify, () => settings.AllowAdultCategory);
        var displayVm = new DisplayViewModel(_displayManager, db, settings, Notify);
        historyVm = new HistoryViewModel(db, Notify);
        var settingsVm = new SettingsViewModel(db, settings, updated => hostVm.ApplySettings(updated), Notify);
        var helpVm = new HelpViewModel();
        var aboutVm = new AboutViewModel();
        var teamSelectionVm = new TeamSelectionViewModel((t1, t2) =>
        {
            hostVm.Team1Name = t1;
            hostVm.Team2Name = t2;
            mainVm?.NavigateToHost();
            Notify($"Loaded teams: {t1} vs {t2}.");
        }, Notify);

        mainVm = new MainViewModel(_displayManager, settings, hostVm, teamSelectionVm, surveyBankVm, displayVm, historyVm, settingsVm, helpVm, aboutVm);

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
