// Edited on Nov 30, 2026 @ 23:30:00 -> Wire up SQLite database, game engine, synthesized soundboard, multi-monitor/casting manager, and FluentUI MainWindow
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DealOrNoDeal.Services;
using DealOrNoDeal.ViewModels;
using Lyracist.Shared;

namespace DealOrNoDeal;

public partial class App : Application
{
    private DealDisplayManager? _displayManager;
    private DealSoundService? _soundService;
    private static DateTime _lastErrorDialogUtc = DateTime.MinValue;

    public App()
    {
        TextBoxSelectionHelper.EnableGlobalSelectAllOnFocus();
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        Globals.LogAppStart("DealOrNoDeal");
        Globals.PurgeOldLogs(14);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        if (!SingleInstanceHelper.EnsureSingleInstance("DealOrNoDeal"))
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);

        try
        {
            var db = new DealDatabaseService();
            db.Initialize();

            var settings = db.LoadSettings();

            var sound = new DealSoundService
            {
                IsEnabled = settings.EnableSoundEffects,
                Volume = settings.SoundVolume
            };
            _soundService = sound;

            var engine = new DealGameEngine(sound)
            {
                HostName = settings.HostName,
                VenueName = settings.VenueName,
                BankerPersonality = settings.BankerPersonality
            };

            var audienceVm = new AudienceDisplayViewModel();
            var displayManager = new DealDisplayManager(audienceVm);
            _displayManager = displayManager;

            MainViewModel? mainVm = null;
            HistoryViewModel? historyVm = null;
            GameHostViewModel? gameHostVm = null;

            void Notify(string msg) => mainVm?.Notify(msg);
            // History reloads when its tab is opened (MainViewModel.NavigateToHistory), so saves need not refresh it.
            void OnHistoryChanged() { }

            gameHostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, Notify, OnHistoryChanged);

            var prizeBoardVm = new PrizeBoardEditorViewModel(
                db,
                Notify,
                presetId => gameHostVm.ReloadPresets(presetId),
                preset =>
                {
                    gameHostVm.LaunchWithPreset(preset);
                    mainVm?.NavigateToHost();
                });

            var displayCastVm = new DisplayCastViewModel(displayManager, db, settings, Notify);

            historyVm = new HistoryViewModel(
                db,
                record =>
                {
                    gameHostVm.LoadSavedGame(record);
                    mainVm?.NavigateToHost();
                },
                Notify);

            var settingsVm = new SettingsViewModel(
                db,
                settings,
                updated =>
                {
                    gameHostVm.ApplySettings(updated);
                    sound.IsEnabled = updated.EnableSoundEffects;
                    sound.Volume = updated.SoundVolume;
                },
                Notify);

            var helpVm = new HelpViewModel();
            var aboutVm = new AboutViewModel();

            mainVm = new MainViewModel(
                displayManager,
                settings,
                gameHostVm,
                prizeBoardVm,
                displayCastVm,
                historyVm,
                settingsVm,
                helpVm,
                aboutVm);

            var mainWindow = new MainWindow { DataContext = mainVm };
            MainWindow = mainWindow;
            mainWindow.Show();

            if (settings.AutoOpenAudienceDisplay)
            {
                displayManager.OpenSelectedMonitors(settings.SelectedMonitorDeviceNames);
            }
        }
        catch (Exception ex)
        {
            Globals.LogError("DealOrNoDeal", "App.OnStartup", ex);
            MessageBox.Show(
                $"Deal or No Deal failed to start:\n\n{ex.Message}",
                "Deal or No Deal — Startup Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _displayManager?.Dispose(); } catch { }
        try { _soundService?.Dispose(); } catch { }
        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Globals.LogError("DealOrNoDeal", "DispatcherUnhandledException", e.Exception);
        e.Handled = true;

        // Never stack modal dialogs during a live show: show at most one per 10 seconds, otherwise just log.
        var now = DateTime.UtcNow;
        if (now - _lastErrorDialogUtc < TimeSpan.FromSeconds(10)) return;
        _lastErrorDialogUtc = now;

        if (Current?.MainWindow?.DataContext is MainViewModel vm)
        {
            vm.Notify($"Unexpected error (logged): {e.Exception.Message}");
        }
        else
        {
            MessageBox.Show(
                $"An unexpected error occurred:\n{e.Exception.Message}",
                "Deal or No Deal",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private static void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            Globals.LogError("DealOrNoDeal", "AppDomainUnhandledException", ex);
        }
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        Globals.LogError("DealOrNoDeal", "UnobservedTaskException", e.Exception);
        e.SetObserved();
    }
}
