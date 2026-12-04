// Created on Dec 3, 2026 @ 11:27:00 -> Code-behind for UpdateAvailableWindow handling download progress, SHA-256 verification, cancellation, and silent installer handoff
using System.Globalization;
using System.Threading;
using System.Windows;
using Lyracist.Shared;

namespace DealOrNoDeal.Views;

public partial class UpdateAvailableWindow : Window
{
    private readonly AppUpdateService _updateService;
    private readonly AppUpdateManifest _manifest;
    private readonly Action<string> _onInstallerReady;
    private CancellationTokenSource? _downloadCts;
    private bool _isDownloading;

    public bool SkipVersionRequested { get; private set; }
    public bool InstallLaunched { get; private set; }

    public UpdateAvailableWindow(
        AppUpdateService updateService,
        string currentVersion,
        AppUpdateManifest manifest,
        Action<string> onInstallerReady)
    {
        InitializeComponent();

        _updateService = updateService ?? throw new ArgumentNullException(nameof(updateService));
        _manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
        _onInstallerReady = onInstallerReady ?? throw new ArgumentNullException(nameof(onInstallerReady));

        CurrentVersionText.Text = $"v{currentVersion}";
        NewVersionText.Text = $"v{manifest.Version}";

        var metaParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(manifest.BuildVersion))
        {
            metaParts.Add($"Build {manifest.BuildVersion.Trim()}");
        }
        if (DateTime.TryParse(manifest.PublishedUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var pubUtc))
        {
            metaParts.Add(pubUtc.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.CurrentCulture));
        }
        if (metaParts.Count > 0)
        {
            BuildMetaText.Text = string.Join("  •  ", metaParts);
            BuildMetaText.Visibility = Visibility.Visible;
        }

        ReleaseNotesText.Text = string.IsNullOrWhiteSpace(manifest.ReleaseNotes)
            ? "Includes the latest improvements, features, and stability fixes for Deal or No Deal — Host Edition."
            : manifest.ReleaseNotes.Trim();
    }

    private async void OnInstallClick(object sender, RoutedEventArgs e)
    {
        if (_isDownloading) return;

        _isDownloading = true;
        ErrorPanel.Visibility = Visibility.Collapsed;
        ProgressPanel.Visibility = Visibility.Visible;
        DownloadProgressBar.Value = 0;
        ProgressPercentText.Text = "0%";
        ProgressStatusText.Text = "Downloading update from maidonww.com...";
        InstallButton.IsEnabled = false;
        SkipButton.IsEnabled = false;
        LaterButton.Content = "Cancel";

        _downloadCts = new CancellationTokenSource();
        var progress = new Progress<double>(pct =>
        {
            DownloadProgressBar.Value = pct;
            ProgressPercentText.Text = $"{Math.Round(pct)}%";
            if (pct >= 100.0)
            {
                ProgressStatusText.Text = "Verifying installer SHA-256 checksum...";
            }
        });

        try
        {
            string installerPath = await _updateService.DownloadInstallerAsync(
                _manifest,
                "DealOrNoDeal_Updates",
                progress,
                _downloadCts.Token);

            ProgressStatusText.Text = "Launching silent installer...";
            InstallLaunched = true;
            _onInstallerReady(installerPath);
            DialogResult = true;
            Close();
        }
        catch (OperationCanceledException)
        {
            ProgressPanel.Visibility = Visibility.Collapsed;
            ResetButtons();
        }
        catch (Exception ex)
        {
            Globals.LogError("DealOrNoDeal", "UpdateAvailableWindow.OnInstallClick", ex);
            ProgressPanel.Visibility = Visibility.Collapsed;
            ErrorText.Text = $"Update download failed: {ex.Message}";
            ErrorPanel.Visibility = Visibility.Visible;
            ResetButtons();
        }
        finally
        {
            _downloadCts?.Dispose();
            _downloadCts = null;
            _isDownloading = false;
        }
    }

    private void ResetButtons()
    {
        InstallButton.IsEnabled = true;
        SkipButton.IsEnabled = true;
        LaterButton.Content = "Remind Me Later";
    }

    private void OnSkipClick(object sender, RoutedEventArgs e)
    {
        if (_isDownloading) return;
        SkipVersionRequested = true;
        DialogResult = false;
        Close();
    }

    private void OnLaterOrCancelClick(object sender, RoutedEventArgs e)
    {
        if (_isDownloading)
        {
            try { _downloadCts?.Cancel(); } catch { }
            return;
        }

        DialogResult = false;
        Close();
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (_isDownloading && _downloadCts != null)
        {
            try { _downloadCts.Cancel(); } catch { }
        }
        base.OnClosing(e);
    }
}
