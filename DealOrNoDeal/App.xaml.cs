// Edited on Dec 6, 2026 @ 09:54:00 -> Initialize DealGameEngine.DramaticProveoutOffers from persisted DealSettings
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using DealOrNoDeal.ViewModels;
using DealOrNoDeal.Views;
using Lyracist.Shared;

namespace DealOrNoDeal;

public partial class App : Application
{
    private DealDisplayManager? _displayManager;
    private DealSoundService? _soundService;
    private GameHostViewModel? _gameHostVm;
    private readonly AppUpdateService _updateService = new();
    private bool _isCheckingForUpdates;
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
                IsBgmEnabled = settings.EnableBackgroundMusic,
                Volume = settings.SoundVolume
            };
            _soundService = sound;

            var engine = new DealGameEngine(sound)
            {
                HostName = settings.HostName,
                VenueName = settings.VenueName,
                BankerPersonality = settings.BankerPersonality,
                DramaticProveoutOffers = settings.DramaticProveoutOffers
            };

            var audienceVm = new AudienceDisplayViewModel();
            var displayManager = new DealDisplayManager(audienceVm);
            _displayManager = displayManager;
            var recovery = new GameRecoveryService();
            var aiTelemetry = new AiTelemetryService();
            aiTelemetry.PurgeExpiredFiles(AiTelemetryService.DefaultRetentionDays);

            MainViewModel? mainVm = null;
            HistoryViewModel? historyVm = null;
            GameHostViewModel? gameHostVm = null;
            AboutViewModel? aboutVm = null;

            void Notify(string msg) => mainVm?.Notify(msg);
            // History reloads when its tab is opened (MainViewModel.NavigateToHistory), so saves need not refresh it.
            void OnHistoryChanged() { }

            Task CheckUpdatesManualAsync() => RunUpdateCheckAsync(
                db,
                settings,
                isManual: true,
                aboutVm,
                Notify);

            gameHostVm = new GameHostViewModel(engine, db, sound, audienceVm, settings, Notify, OnHistoryChanged, recovery, aiTelemetry);
            _gameHostVm = gameHostVm;

            var contestantDrawVm = new ContestantDrawViewModel(
                db,
                displayManager,
                audienceVm,
                sound,
                settings,
                () => audienceVm.PreGameTopPrizeFormatted,
                winnerName =>
                {
                    gameHostVm.ContestantName = winnerName;
                    mainVm?.NavigateToHost();
                },
                scene => gameHostVm.SelectedSceneOverride = scene,
                Notify,
                () => gameHostVm.IsGameActive);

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
                    contestantDrawVm.ApplySettings(updated);
                    sound.IsEnabled = updated.EnableSoundEffects;
                    sound.Volume = updated.SoundVolume;
                },
                Notify,
                CheckUpdatesManualAsync);

            var helpVm = new HelpViewModel();
            aboutVm = new AboutViewModel(CheckUpdatesManualAsync);

            mainVm = new MainViewModel(
                displayManager,
                settings,
                gameHostVm,
                contestantDrawVm,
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
                        $"  • Progress: Round {snap.CurrentRound} ({unopened}/{snap.Cases.Count} cases remaining)\n" +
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
            // Silent background update check on startup (never interrupts an active or restored game, silent when offline)
            if (settings.AutoCheckForUpdates && !gameHostVm.IsGameActive)
            {
                _ = Task.Run(async () =>
                {
                    await Task.Delay(2500).ConfigureAwait(false);
                    await Dispatcher.InvokeAsync(() =>
                        RunUpdateCheckAsync(db, settings, isManual: false, aboutVm, Notify));
                });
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

    private async Task RunUpdateCheckAsync(
        IDealDatabaseService db,
        DealSettings settings,
        bool isManual,
        AboutViewModel? aboutVm,
        Action<string> notify)
    {
        if (_isCheckingForUpdates) return;
        _isCheckingForUpdates = true;

        try
        {
            string url = string.IsNullOrWhiteSpace(settings.UpdateManifestUrl)
                ? AppUpdateService.DefaultDealOrNoDealManifestUrl
                : settings.UpdateManifestUrl.Trim();

            var result = await _updateService.CheckForUpdateAsync(url, Assembly.GetExecutingAssembly());

            if (result.Status == UpdateCheckStatus.Error)
            {
                Globals.LogInfo("DealOrNoDeal", $"Update check skipped/failed ({url}): {result.ErrorMessage}");
                if (isManual)
                {
                    string msg = $"Could not check for updates: {result.ErrorMessage}";
                    if (aboutVm != null) aboutVm.UpdateStatusText = msg;
                    notify(msg);
                    MessageBox.Show(
                        MainWindow,
                        $"Unable to reach the update server:\n\n{result.ErrorMessage}\n\nCheck your internet connection or Update Manifest URL in Settings.",
                        "Deal or No Deal — Update Check",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                return;
            }

            if (result.Status == UpdateCheckStatus.UpToDate)
            {
                string msg = $"You're up to date! (Package Version {result.CurrentVersion})";
                if (aboutVm != null) aboutVm.UpdateStatusText = msg;
                if (isManual)
                {
                    notify(msg);
                    MessageBox.Show(
                        MainWindow,
                        $"Deal or No Deal is up to date!\n\nInstalled Package Version: {result.CurrentVersion}\nBuild: {result.CurrentBuildVersion}",
                        "Deal or No Deal — Up to Date",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                return;
            }

            // Update available!
            var manifest = result.Manifest!;
            if (aboutVm != null)
            {
                aboutVm.UpdateStatusText = $"Update available: Package Version {manifest.Version}";
            }

            // On automatic startup checks, respect "Skip This Version" and never interrupt an active game
            if (!isManual)
            {
                if (string.Equals(settings.SkippedUpdateVersion?.Trim(), manifest.Version.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                if (_gameHostVm != null && _gameHostVm.IsGameActive)
                {
                    return;
                }
            }

            notify($"Update available: v{manifest.Version}!");

            var dialog = new UpdateAvailableWindow(
                _updateService,
                result.CurrentVersion,
                manifest,
                installerPath =>
                {
                    try { _gameHostVm?.FlushOnCleanExit(); } catch { }
                    try { _displayManager?.Dispose(); } catch { }
                    try { _soundService?.Dispose(); } catch { }

                    AppUpdateService.LaunchInnoInstaller(installerPath, silent: true);
                    Shutdown();
                });

            if (MainWindow != null && MainWindow.IsLoaded)
            {
                dialog.Owner = MainWindow;
            }

            dialog.ShowDialog();

            if (dialog.SkipVersionRequested)
            {
                settings.SkippedUpdateVersion = manifest.Version.Trim();
                db.SaveSettings(settings);
                if (aboutVm != null) aboutVm.UpdateStatusText = $"Skipped update v{manifest.Version}.";
                notify($"Skipped update v{manifest.Version}. You can still install it anytime via Check for Updates.");
            }
        }
        catch (Exception ex)
        {
            Globals.LogError("DealOrNoDeal", "App.RunUpdateCheckAsync", ex);
        }
        finally
        {
            _isCheckingForUpdates = false;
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
