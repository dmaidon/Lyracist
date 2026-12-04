// Edited on Dec 4, 2026 @ 13:04:00 -> Add GenerateQrCodeDataUri and secondary-monitor auto-open helper for Phone Sign-Up Audience announcement
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DealOrNoDeal.Models;
using DealOrNoDeal.ViewModels;
using DealOrNoDeal.Views;
using Lyracist.Shared;
using QRCoder;

namespace DealOrNoDeal.Services;

public sealed class DealDisplayManager : IDisposable
{
    private readonly AudienceDisplayViewModel _audienceVm;
    private readonly IChromecastDiscoveryService _chromecastDiscovery;
    private readonly IChromecastSender _chromecastSender;
    private readonly CastingService _castingService;
    private readonly DealWebCastServer _webCastServer;
    private readonly Dictionary<string, AudienceWindow> _monitorWindows = new(StringComparer.OrdinalIgnoreCase);
    private AudienceWindow? _offscreenCaptureWindow;
    private ChromecastDevice? _activeChromecast;
    private bool _disposed;

    public event EventHandler? DisplayStateChanged;
    public event EventHandler? MonitorsChanged;

    public bool HasActiveLocalDisplays => _monitorWindows.Count > 0;
    public int ActiveLocalDisplayCount => _monitorWindows.Count;
    public bool IsWebCastRunning => _webCastServer.IsRunning;
    public bool IsChromecastActive => _activeChromecast != null;
    public string? ActiveChromecastName => _activeChromecast?.Name;
    public string WebCastBoardUrl => _webCastServer.BoardUrl;
    public string WebCastApplyUrl => _webCastServer.ApplyUrl;
    public string WebCastMjpegUrl => _webCastServer.MjpegUrl;

    public DealDisplayManager(AudienceDisplayViewModel audienceVm)
    {
        _audienceVm = audienceVm;
        _chromecastDiscovery = new ChromecastDiscoveryService();
        _chromecastSender = new ChromecastSender();

        var renderer = new RotationRenderer(GetCaptureSource);
        _castingService = new CastingService(
            new MiracastController(),
            _chromecastSender,
            new BrowserCastServer(),
            renderer);
        _webCastServer = new DealWebCastServer(BuildPayloadOnUiThread, renderer);

        MonitorEnumerator.MonitorsChanged += OnSystemMonitorsChanged;
    }

    public void SetApplicantCallbacks(
        Func<ApplicantPortalInfo> infoProvider,
        Func<string, ApplicantSubmitResult> submitHandler)
    {
        _webCastServer.SetApplicantCallbacks(infoProvider, submitHandler);
    }

    public List<DisplayMonitorItem> GetMonitors(IEnumerable<string>? selectedDeviceNames = null, bool forceRefresh = false)
    {
        var selectedSet = new HashSet<string>(selectedDeviceNames ?? [], StringComparer.OrdinalIgnoreCase);
        var raw = MonitorEnumerator.GetMonitors(forceRefresh);

        // If user hasn't picked a monitor yet, pre-select first non-primary monitor if present
        bool autoSelectSecondary = selectedSet.Count == 0 && raw.Count > 1;

        return raw.Select(m => new DisplayMonitorItem
        {
            Index = m.Index,
            DeviceName = m.DeviceName,
            IsPrimary = m.IsPrimary,
            Width = m.Width,
            Height = m.Height,
            X = m.X,
            Y = m.Y,
            IsSelected = selectedSet.Contains(m.DeviceName) || (autoSelectSecondary && !m.IsPrimary && m.Index == 1),
            IsProjecting = _monitorWindows.ContainsKey(m.DeviceName)
        }).ToList();
    }

    public bool IsProjectingToMonitor(string deviceName) => _monitorWindows.ContainsKey(deviceName);

    public int OpenSelectedMonitors(IEnumerable<string> deviceNames)
    {
        var targets = deviceNames.Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        Screen[] screens = Screen.AllScreens;
        if (screens.Length == 0) return 0;

        if (targets.Count == 0)
        {
            var fallback = screens.Length > 1 ? screens[1] : screens[0];
            targets.Add(fallback.DeviceName);
        }

        int opened = 0;
        foreach (string deviceName in targets)
        {
            var screen = screens.FirstOrDefault(s => string.Equals(s.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
            if (screen == null) continue;

            OpenOnScreen(screen);
            opened++;
        }

        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
        return opened;
    }

    public bool ToggleMonitorDisplay(string deviceName)
    {
        if (_monitorWindows.TryGetValue(deviceName, out var existing))
        {
            _monitorWindows.Remove(deviceName);
            try { existing.Close(); } catch { }
            DisplayStateChanged?.Invoke(this, EventArgs.Empty);
            return false;
        }

        var screen = Screen.AllScreens.FirstOrDefault(s => string.Equals(s.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase));
        if (screen == null) return false;

        OpenOnScreen(screen);
        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void OpenOnScreen(Screen screen)
    {
        if (_monitorWindows.TryGetValue(screen.DeviceName, out var existing) && existing.IsLoaded)
        {
            WindowPositioner.FillArea(existing, screen.Bounds);
            existing.Activate();
            return;
        }

        var win = new AudienceWindow
        {
            DataContext = _audienceVm,
            MonitorDeviceName = screen.DeviceName
        };

        win.Closed += (_, _) =>
        {
            _monitorWindows.Remove(screen.DeviceName);
            DisplayStateChanged?.Invoke(this, EventArgs.Empty);
        };

        WindowPositioner.FillArea(win, screen.Bounds);
        _monitorWindows[screen.DeviceName] = win;
        win.Show();
        WindowPositioner.FillArea(win, screen.Bounds);
    }

    public void CloseAllLocalDisplays()
    {
        var openWindows = _monitorWindows.Values.ToList();
        _monitorWindows.Clear();
        foreach (var w in openWindows)
        {
            try { w.Close(); } catch { }
        }
        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void IdentifyMonitors()
    {
        Screen[] screens = Screen.AllScreens;
        var overlays = new List<Window>();

        for (int i = 0; i < screens.Length; i++)
        {
            Screen s = screens[i];
            int displayNumber = i + 1;

            var overlay = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                Topmost = true,
                ShowInTaskbar = false,
                ResizeMode = ResizeMode.NoResize,
                Width = 420,
                Height = 200,
                Content = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(235, 17, 14, 28)),
                    BorderBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11)),
                    BorderThickness = new Thickness(4),
                    CornerRadius = new CornerRadius(18),
                    Padding = new Thickness(24),
                    Child = new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = $"MONITOR {displayNumber}",
                                FontSize = 48,
                                FontWeight = FontWeights.Black,
                                Foreground = new SolidColorBrush(Color.FromRgb(253, 224, 71)),
                                HorizontalAlignment = HorizontalAlignment.Center
                            },
                            new TextBlock
                            {
                                Text = $"{s.Bounds.Width} × {s.Bounds.Height}{(s.Primary ? "  (PRIMARY)" : "")}",
                                FontSize = 18,
                                FontWeight = FontWeights.SemiBold,
                                Foreground = Brushes.White,
                                HorizontalAlignment = HorizontalAlignment.Center,
                                Margin = new Thickness(0, 6, 0, 0)
                            },
                            new TextBlock
                            {
                                Text = s.DeviceName,
                                FontSize = 13,
                                Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175)),
                                HorizontalAlignment = HorizontalAlignment.Center,
                                Margin = new Thickness(0, 4, 0, 0)
                            }
                        }
                    }
                }
            };

            WindowPositioner.CenterInArea(overlay, s.Bounds, 420, 200);
            overlay.Show();
            overlays.Add(overlay);
        }

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            foreach (var o in overlays)
            {
                try { o.Close(); } catch { }
            }
        };
        timer.Start();
    }

    public bool StartWebCast(int port)
    {
        EnsureCaptureWindowReady();
        bool started = _webCastServer.Start(port);
        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
        return started;
    }

    public void StopWebCast()
    {
        _webCastServer.Stop();
        CloseOffscreenCaptureWindow();
        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task<List<ChromecastDevice>> DiscoverChromecastsAsync() => _chromecastDiscovery.DiscoverAsync();

    public async Task<(bool Success, string Message)> CastToChromecastAsync(ChromecastDevice device, int webCastPort)
    {
        ArgumentNullException.ThrowIfNull(device);

        // Start our crisp HTML5 web board server first
        if (!_webCastServer.IsRunning || _webCastServer.Port != webCastPort)
        {
            if (!StartWebCast(webCastPort))
            {
                return (false, $"Could not start local web cast server on port {webCastPort}.");
            }
        }

        // First try DashCast web URL (ultra-crisp 60fps native HTML5 board on the TV)
        bool ok = await _chromecastSender.CastWebUrlAsync(device, _webCastServer.BoardUrl);
        if (!ok)
        {
            // Fallback to Default Media Receiver with live MJPEG capture stream
            EnsureCaptureWindowReady();
            bool launched = await _chromecastSender.LaunchReceiverAsync(device);
            if (launched)
            {
                ok = await _chromecastSender.SendRotationUrlAsync(device, _webCastServer.MjpegUrl);
            }
        }

        if (ok)
        {
            _activeChromecast = device;
            DisplayStateChanged?.Invoke(this, EventArgs.Empty);
            return (true, $"Casting live board to {device.Name} ({device.Address}).");
        }

        return (false, $"Failed to connect to Chromecast '{device.Name}'. Ensure TV and laptop share the same Wi-Fi/LAN.");
    }

    public async Task StopChromecastAsync()
    {
        if (_activeChromecast != null)
        {
            var dev = _activeChromecast;
            _activeChromecast = null;
            try
            {
                await _chromecastSender.StopCastingAsync(dev);
            }
            catch (Exception ex)
            {
                Globals.LogError("DealOrNoDeal", "StopChromecastAsync", ex);
            }
        }

        await _castingService.StopCastingAsync();
        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public static void OpenWindowsMiracastPanel()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "ms-settings-connectabledevices:devicediscovery",
                UseShellExecute = true
            });
        }
        catch
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "ms-settings:display",
                    UseShellExecute = true
                });
            }
            catch { }
        }
    }

    public static BitmapImage? GenerateQrCodeImage(string url)
    {
        byte[]? pngBytes = GenerateQrCodePngBytes(url);
        if (pngBytes == null) return null;
        try
        {
            using var ms = new MemoryStream(pngBytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public static string GenerateQrCodeDataUri(string url)
    {
        byte[]? pngBytes = GenerateQrCodePngBytes(url);
        return pngBytes != null ? $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}" : string.Empty;
    }

    public static (BitmapImage? Image, string DataUri) GenerateQrCodeBoth(string url)
    {
        byte[]? pngBytes = GenerateQrCodePngBytes(url);
        if (pngBytes == null) return (null, string.Empty);
        try
        {
            using var ms = new MemoryStream(pngBytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();
            return (bmp, $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}");
        }
        catch
        {
            return (null, string.Empty);
        }
    }

    private static byte[]? GenerateQrCodePngBytes(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        try
        {
            using var qrGen = new QRCodeGenerator();
            using var data = qrGen.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
            using var pngQr = new PngByteQRCode(data);
            return pngQr.GetGraphic(10);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Ensures at least one Audience Display window is open when secondary monitors exist so starting
    /// the Phone Sign-Up Server immediately displays the QR code & instructions on the Audience screen.
    /// </summary>
    public int EnsureAudienceOpenIfSecondaryMonitorExists(IEnumerable<string>? preferredDeviceNames)
    {
        if (HasActiveLocalDisplays) return ActiveLocalDisplayCount;
        if (Screen.AllScreens.Length <= 1) return 0;
        return OpenSelectedMonitors(preferredDeviceNames ?? []);
    }

    // The view model's collections are mutated on the UI thread; read them there to avoid torn state.
    private AudienceBroadcastPayload BuildPayloadOnUiThread()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
        {
            return _audienceVm.ToBroadcastPayload();
        }
        return dispatcher.Invoke(() => _audienceVm.ToBroadcastPayload());
    }

    private void CloseOffscreenCaptureWindow()
    {
        var win = _offscreenCaptureWindow;
        if (win == null) return;
        _offscreenCaptureWindow = null;
        var dispatcher = Application.Current?.Dispatcher;
        void Close() { try { win.Close(); } catch { } }
        if (dispatcher == null || dispatcher.CheckAccess()) Close();
        else dispatcher.Invoke(Close);
    }

    private ICaptureSource? GetCaptureSource()
    {
        var active = _monitorWindows.Values.FirstOrDefault(w => w.IsLoaded);
        if (active != null) return active;

        EnsureCaptureWindowReady();
        return _offscreenCaptureWindow;
    }

    private void EnsureCaptureWindowReady()
    {
        if (_monitorWindows.Values.Any(w => w.IsLoaded)) return;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null) return;

        void CreateOffscreen()
        {
            if (_offscreenCaptureWindow != null && _offscreenCaptureWindow.IsLoaded) return;
            _offscreenCaptureWindow = new AudienceWindow
            {
                DataContext = _audienceVm,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -20000,
                Top = -20000,
                Width = 1920,
                Height = 1080,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize
            };
            _offscreenCaptureWindow.Show();
        }

        if (dispatcher.CheckAccess()) CreateOffscreen();
        else dispatcher.Invoke(CreateOffscreen);
    }

    private void OnSystemMonitorsChanged(object? sender, EventArgs e)
    {
        MonitorsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        MonitorEnumerator.MonitorsChanged -= OnSystemMonitorsChanged;
        _webCastServer.Dispose();
        CloseAllLocalDisplays();
        if (_offscreenCaptureWindow != null)
        {
            try { _offscreenCaptureWindow.Close(); } catch { }
            _offscreenCaptureWindow = null;
        }
    }
}
