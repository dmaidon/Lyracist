// Edited on Dec 2, 2026 @ 10:11:00 -> Wire GameRecoveryService for automatic startup power-failure game restoration and clean-exit checkpointing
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
    private GameHostViewModel? _gameHostVm;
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
            var recovery = new GameRecoveryService();

            MainViewModel? mainVm = null;
            HistoryViewModel? historyVm = null;
            GameHostViewModel? gameHostVm = null;

            void Notify(string msg) => mainVm?.Notify(msg);
            // History reloads when its tab is opened (MainViewModel.NavigateToHistory), so saves need not refresh it.
            void OnHistoryChanged() { }

            gameHostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, Notify, OnHistoryChanged, recovery);
            _gameHostVm = gameHostVm;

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

            // Automatic Power-Failure / Crash Recovery check
            if (recovery.HasPendingCheckpoint())
            {
                var checkpoint = recovery.TryLoadCheckpoint();
                if (checkpoint != null)
                {
                    var snap = checkpoint.Snapshot;
                    string contestant = string.IsNullOrWhiteSpace(snap.ContestantName) ? "Unnamed Contestant" : snap.ContestantName;
                    int unopened = snap.Cases.Count(c => !c.IsOpened);
                    string savedLocal = checkpoint.SavedUtc.ToLocalTime().ToString("MMM d, yyyy h:mm:ss tt");
                    string reasonLine = checkpoint.WasCleanExit
                        ? "An unfinished game from your previous session was found:"
                        : "⚡ Unexpected shutdown / power failure detected! Your live game was safely checkpointed:";

                    var result = MessageBox.Show(
                        mainWindow,
                        $"{reasonLine}\n\n" +
                        $"  • Contestant: {contestant}\n" +
                        $"  • Board: {snap.PresetName}\n" +
                        $"  • Progress: Round {snap.CurrentRound} ({unopened}/{snap.Cases.Count} barrels remaining)\n" +
                        $"  • Last Saved: {savedLocal}\n\n" +
                        "Restore this game right where you left off?\n(Choosing No saves it to History & Saves instead.)",
                        "Deal or No Deal — Restore Unfinished Game",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        gameHostVm.RestoreFromRecoveryCheckpoint(checkpoint);
                    }
                    else
                    {
                        gameHostVm.ArchiveRecoveryCheckpoint(checkpoint);
                        recovery.ClearCheckpoint();
                        mainVm.Notify("Started fresh (the previous game was saved to History & Saves).");
                    }
                }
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
        try { _gameHostVm?.FlushOnCleanExit(); } catch { }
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
