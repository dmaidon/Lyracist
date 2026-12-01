// Created on Nov 30, 2026 @ 23:06:00 -> Multi-monitor projection, Chromecast discovery/casting, Miracast, and Smart TV BrowserCast ViewModel
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DealOrNoDeal.Models;
using DealOrNoDeal.Services;
using Lyracist.Shared;

namespace DealOrNoDeal.ViewModels;

public partial class DisplayCastViewModel : ObservableObject
{
    private readonly DealDisplayManager _displayManager;
    private readonly IDealDatabaseService _db;
    private readonly DealSettings _settings;
    private readonly Action<string> _notify;

    public ObservableCollection<DisplayMonitorItem> Monitors { get; } = [];
    public ObservableCollection<ChromecastDevice> ChromecastDevices { get; } = [];

    [ObservableProperty]
    private ChromecastDevice? _selectedChromecast;

    [ObservableProperty]
    private bool _isScanningChromecasts;

    [ObservableProperty]
    private bool _isChromecastActive;

    [ObservableProperty]
    private string _chromecastStatusText = "No Chromecast connected. Click Scan to discover Google Cast TVs on your LAN.";

    [ObservableProperty]
    private int _webCastPort = 8088;

    [ObservableProperty]
    private bool _isWebCastRunning;

    [ObservableProperty]
    private string _webCastBoardUrl = string.Empty;

    [ObservableProperty]
    private string _webCastMjpegUrl = string.Empty;

    [ObservableProperty]
    private BitmapImage? _webCastQrImage;

    [ObservableProperty]
    private string _localDisplaySummary = "No audience monitor open";

    public DisplayCastViewModel(
        DealDisplayManager displayManager,
        IDealDatabaseService db,
        DealSettings settings,
        Action<string> notify)
    {
        _displayManager = displayManager;
        _db = db;
        _settings = settings;
        _notify = notify;
        _webCastPort = settings.WebCastPort;

        _displayManager.DisplayStateChanged += (_, _) => RefreshDisplayStatus();
        _displayManager.MonitorsChanged += (_, _) => RefreshMonitors();

        RefreshMonitors();
        RefreshDisplayStatus();
    }

    [RelayCommand]
    public void RefreshMonitors()
    {
        var items = _displayManager.GetMonitors(_settings.SelectedMonitorDeviceNames, forceRefresh: true);
        Monitors.Clear();
        foreach (var item in items)
        {
            item.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(DisplayMonitorItem.IsSelected))
                {
                    PersistSelectedMonitors();
                }
            };
            Monitors.Add(item);
        }
        RefreshDisplayStatus();
    }

    [RelayCommand]
    private void IdentifyMonitors()
    {
        _displayManager.IdentifyMonitors();
        _notify("Flashing Monitor ID overlays across all connected displays.");
    }

    [RelayCommand]
    private void ProjectToSelectedMonitors()
    {
        var selected = Monitors.Where(m => m.IsSelected).Select(m => m.DeviceName).ToList();
        PersistSelectedMonitors();
        int opened = _displayManager.OpenSelectedMonitors(selected);
        RefreshDisplayStatus();
        _notify(opened > 0
            ? $"Projecting Audience Board to {opened} {(opened == 1 ? "monitor" : "monitors")}."
            : "No monitors available to project.");
    }

    [RelayCommand]
    private void ToggleSingleMonitor(DisplayMonitorItem? monitor)
    {
        if (monitor == null) return;
        bool isNowOpen = _displayManager.ToggleMonitorDisplay(monitor.DeviceName);
        if (isNowOpen && !monitor.IsSelected)
        {
            monitor.IsSelected = true;
            PersistSelectedMonitors();
        }
        RefreshDisplayStatus();
        _notify(isNowOpen
            ? $"Opened Audience Board on Monitor {monitor.Index + 1}."
            : $"Closed Audience Board on Monitor {monitor.Index + 1}.");
    }

    [RelayCommand]
    private void CloseAllLocalDisplays()
    {
        _displayManager.CloseAllLocalDisplays();
        RefreshDisplayStatus();
        _notify("Closed all local Audience Display windows.");
    }

    [RelayCommand]
    private void StartOrToggleWebCast()
    {
        if (_displayManager.IsWebCastRunning)
        {
            _displayManager.StopWebCast();
            RefreshDisplayStatus();
            _notify("Stopped Smart TV / BrowserCast server.");
            return;
        }

        _settings.WebCastPort = WebCastPort is >= 1024 and <= 65535 ? WebCastPort : 8088;
        _db.SaveSettings(_settings);

        if (_displayManager.StartWebCast(_settings.WebCastPort))
        {
            RefreshDisplayStatus();
            _notify($"Smart TV / BrowserCast live at {_displayManager.WebCastBoardUrl}");
        }
        else
        {
            _notify($"Could not bind port {_settings.WebCastPort}. Try another port (e.g., 8089).");
        }
    }

    [RelayCommand]
    private void CopyBoardUrl()
    {
        if (string.IsNullOrWhiteSpace(WebCastBoardUrl)) return;
        try
        {
            Clipboard.SetText(WebCastBoardUrl);
            _notify($"Copied {WebCastBoardUrl} to clipboard.");
        }
        catch { }
    }

    [RelayCommand]
    private void CopyMjpegUrl()
    {
        if (string.IsNullOrWhiteSpace(WebCastMjpegUrl)) return;
        try
        {
            Clipboard.SetText(WebCastMjpegUrl);
            _notify($"Copied {WebCastMjpegUrl} to clipboard.");
        }
        catch { }
    }

    [RelayCommand]
    private async Task ScanChromecastsAsync()
    {
        if (IsScanningChromecasts) return;
        IsScanningChromecasts = true;
        ChromecastStatusText = "Scanning local network (mDNS) for Chromecast / Google TV devices...";
        try
        {
            var found = await _displayManager.DiscoverChromecastsAsync();
            ChromecastDevices.Clear();
            foreach (var d in found) ChromecastDevices.Add(d);

            if (ChromecastDevices.Count > 0)
            {
                SelectedChromecast ??= ChromecastDevices[0];
                ChromecastStatusText = $"Found {ChromecastDevices.Count} Google Cast {(ChromecastDevices.Count == 1 ? "device" : "devices")}.";
            }
            else
            {
                ChromecastStatusText = "No Chromecast devices found on LAN. Verify Wi-Fi / multicast or use Smart TV BrowserCast URL.";
            }
        }
        catch (Exception ex)
        {
            ChromecastStatusText = $"Discovery failed: {ex.Message}";
        }
        finally
        {
            IsScanningChromecasts = false;
        }
    }

    [RelayCommand]
    private async Task CastToSelectedChromecastAsync()
    {
        if (SelectedChromecast == null)
        {
            _notify("Select a discovered Chromecast device first.");
            return;
        }

        ChromecastStatusText = $"Connecting to {SelectedChromecast.Name}...";
        var (ok, msg) = await _displayManager.CastToChromecastAsync(SelectedChromecast, WebCastPort);
        ChromecastStatusText = msg;
        RefreshDisplayStatus();
        _notify(msg);
    }

    [RelayCommand]
    private async Task StopChromecastAsync()
    {
        await _displayManager.StopChromecastAsync();
        ChromecastStatusText = "Chromecast disconnected.";
        RefreshDisplayStatus();
        _notify("Stopped Chromecast session.");
    }

    [RelayCommand]
    private void OpenMiracastPanel()
    {
        DealDisplayManager.OpenWindowsMiracastPanel();
        _notify("Opened Windows Wireless Display (Miracast) panel. Once connected, click Refresh Monitors.");
    }

    private void PersistSelectedMonitors()
    {
        _settings.SelectedMonitorDeviceNames = Monitors
            .Where(m => m.IsSelected)
            .Select(m => m.DeviceName)
            .ToList();
        _db.SaveSettings(_settings);
    }

    private void RefreshDisplayStatus()
    {
        foreach (var m in Monitors)
        {
            m.IsProjecting = _displayManager.IsProjectingToMonitor(m.DeviceName);
        }

        int activeCount = _displayManager.ActiveLocalDisplayCount;
        LocalDisplaySummary = activeCount > 0
            ? $"Projecting live on {activeCount} local {(activeCount == 1 ? "monitor" : "monitors")}"
            : "No local monitor projection active";

        IsWebCastRunning = _displayManager.IsWebCastRunning;
        WebCastBoardUrl = _displayManager.WebCastBoardUrl;
        WebCastMjpegUrl = _displayManager.WebCastMjpegUrl;
        WebCastQrImage = IsWebCastRunning ? DealDisplayManager.GenerateQrCodeImage(WebCastBoardUrl) : null;

        IsChromecastActive = _displayManager.IsChromecastActive;
        if (IsChromecastActive && !string.IsNullOrWhiteSpace(_displayManager.ActiveChromecastName))
        {
            ChromecastStatusText = $"LIVE CASTING → {_displayManager.ActiveChromecastName}";
        }
    }
}
