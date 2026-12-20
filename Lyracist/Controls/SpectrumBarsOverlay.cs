// Edited on Nov 28, 2026 @ 10:04:15 -> Guard against null App.AppHost in XAML designer and uninitialized host contexts in SpectrumBarsOverlay.Hook()
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Lyracist.Core.Helpers;
using Lyracist.Services.Media;
using Lyracist.Shared;
using Microsoft.Extensions.DependencyInjection;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace Lyracist.Controls;

/// <summary>
/// Draws live frequency bars across the bottom of a screen. <see cref="Screen"/> picks which per-screen
/// toggle ("Rotation" or "DjBanners") controls it. The per-frame hook is attached only while shown.
/// </summary>
public sealed class SpectrumBarsOverlay : Canvas
{
    private const int BarCount = 48;
    private static int _activeCount;

    /// <summary>True while any overlay is capturing, so the Lyrics window doesn't stop a capture it doesn't own.</summary>
    public static bool AnyActive => _activeCount > 0;

    public static readonly DependencyProperty ScreenProperty = DependencyProperty.Register(
        nameof(Screen), typeof(string), typeof(SpectrumBarsOverlay),
        new PropertyMetadata("Rotation", (d, _) => ((SpectrumBarsOverlay)d).Refresh()));

    public string Screen
    {
        get => (string)GetValue(ScreenProperty);
        set => SetValue(ScreenProperty, value);
    }

    private readonly Rectangle[] _bars = new Rectangle[BarCount];
    private readonly Rectangle[] _caps = new Rectangle[BarCount];
    private readonly Rectangle[] _capsLow = new Rectangle[BarCount];
        private readonly SpectrumPeakCaps _peakCaps = new();
        private static readonly System.Windows.Media.Brush CapBrush = CreateCapBrush();

        private static System.Windows.Media.Brush CreateCapBrush()
        {
            var b = new SolidColorBrush(System.Windows.Media.Color.FromArgb(230, 255, 255, 255));
            b.Freeze();
            return b;
        }
    private IAudioSpectrumService? _service;
    private bool _hooked;
    private string _appliedStyle = string.Empty;

    public SpectrumBarsOverlay()
    {
        IsHitTestVisible = false;
        Visibility = Visibility.Collapsed;
        ClipToBounds = true;

        for (int i = 0; i < BarCount; i++)
        {
            var rect = new Rectangle { RadiusX = 3, RadiusY = 3 };
            _bars[i] = rect;
            Children.Add(rect);
        }
        for (int i = 0; i < BarCount; i++)
        {
            var cap = new Rectangle { RadiusX = 1.5, RadiusY = 1.5, Height = 3, Fill = CapBrush };
            _caps[i] = cap;
            Children.Add(cap);
            var capLow = new Rectangle { RadiusX = 1.5, RadiusY = 1.5, Height = 3, Fill = CapBrush, Visibility = Visibility.Collapsed };
            _capsLow[i] = capLow;
            Children.Add(capLow);
        }

        Loaded += (_, _) =>
        {
            AppSettings.VisualizerScreensChanged += Refresh;
            Refresh();
        };
        Unloaded += (_, _) =>
        {
            AppSettings.VisualizerScreensChanged -= Refresh;
            Unhook();
        };
    }

    private bool WantsBars => Screen == "DjBanners" ? AppSettings.ShowVisualizerOnDjBanners : AppSettings.ShowVisualizerOnRotation;

    private void Refresh()
    {
        if (DesignerProperties.GetIsInDesignMode(this))
        {
            return;
        }

        if (IsLoaded && WantsBars)
        {
            Visibility = Visibility.Visible;
            Hook();
        }
        else
        {
            Unhook();
            Visibility = Visibility.Collapsed;
        }
    }

    private void Hook()
    {
        if (_hooked || DesignerProperties.GetIsInDesignMode(this)) return;
        _service ??= App.AppHost?.Services?.GetService<IAudioSpectrumService>();
        if (_service == null) return;
        _service.Start();
        _activeCount++;
        CompositionTarget.Rendering += OnRendering;
        _hooked = true;
    }

    private void Unhook()
    {
        if (!_hooked) return;
        CompositionTarget.Rendering -= OnRendering;
        _hooked = false;
        _activeCount--;
        if (_activeCount == 0 && !AppSettings.EnableLyricsVisualizer) _service?.Stop();
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        double width = ActualWidth;
        double height = ActualHeight;
        if (width <= 0 || height <= 0 || _service == null) return;

        if (!_service.IsCapturing) _service.Start();

        string style = AppSettings.LyricsVisualizerStyle;
        if (style != _appliedStyle)
        {
            for (int i = 0; i < BarCount; i++)
            {
                var brush = SpectrumBarStyles.GetBarBrush(style, i, BarCount);
                brush.Freeze();
                _bars[i].Fill = brush;
            }
            _appliedStyle = style;
        }
        Opacity = AppSettings.LyricsVisualizerOpacity;

        float[] bands = _service.GetFrequencyBands(BarCount);
        double slot = width / BarCount;
        double barWidth = Math.Max(2, slot * 0.72);
        float[] caps = _peakCaps.Update(bands);

        // Kicks and bass hits lift the whole display's brightness slightly.
        Opacity = Math.Min(1.0, Opacity * (0.88 + (0.12 * Math.Min(1f, SpectrumPeakCaps.BassEnergy(bands) * 1.5f))));

        SpectrumLayout layout = SpectrumBarStyles.GetLayout(style);
        for (int i = 0; i < BarCount; i++)
        {
            // The analyzer already applies attack and gravity, so bars follow its values directly.
            double barH = SpectrumBarStyles.SlotValue(layout, bands, i) * height;
            double capH = SpectrumBarStyles.SlotValue(layout, caps, i) * height;
            double left = (i * slot) + ((slot - barWidth) / 2);
            var rect = _bars[i];
            var cap = _caps[i];
            var capLow = _capsLow[i];
            rect.Width = cap.Width = capLow.Width = barWidth;
            SetLeft(rect, left);
            SetLeft(cap, left);
            SetLeft(capLow, left);

            if (layout == SpectrumLayout.Mirrored)
            {
                double h = Math.Max(2, barH);
                rect.Height = h;
                SetBottom(rect, (height - h) / 2);
                bool showCap = capH > barH + 4;
                cap.Visibility = capLow.Visibility = showCap ? Visibility.Visible : Visibility.Collapsed;
                SetBottom(cap, Math.Min((height + capH) / 2, height - 3));
                SetBottom(capLow, Math.Max((height - capH) / 2 - 3, 0));
            }
            else
            {
                rect.Height = Math.Max(2, barH);
                SetBottom(rect, 0);
                capLow.Visibility = Visibility.Collapsed;
                cap.Visibility = capH > barH + 2 ? Visibility.Visible : Visibility.Collapsed;
                SetBottom(cap, Math.Min(capH, Math.Max(0, height - 3)));
            }
        }
    }
}
