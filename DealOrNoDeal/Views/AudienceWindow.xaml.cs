// Created on Nov 30, 2026 @ 22:53:00 -> AudienceWindow code-behind implementing ICaptureSource for wireless/network casting and fullscreen keyboard toggles
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Lyracist.Shared;

namespace DealOrNoDeal.Views;

public partial class AudienceWindow : Window, ICaptureSource
{
    public string MonitorDeviceName { get; set; } = string.Empty;

    public AudienceWindow()
    {
        InitializeComponent();
    }

    public BitmapSource CaptureBitmap()
    {
        double width = ActualWidth;
        double height = ActualHeight;

        if (width <= 0) width = 1920;
        if (height <= 0) height = 1080;

        var rtb = new RenderTargetBitmap(
            (int)width,
            (int)height,
            96,
            96,
            PixelFormats.Pbgra32);

        rtb.Render(this);
        return rtb;
    }

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11)
        {
            ToggleFullscreen();
        }
        else if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnToggleFullscreenClick(object sender, RoutedEventArgs e) => ToggleFullscreen();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void ToggleFullscreen()
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
        }
        else
        {
            WindowState = WindowState.Maximized;
        }
    }
}
