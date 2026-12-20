// Created on Oct 3, 2026 @ 14:58:00 -> Reusable bottom-of-screen synth bar overlay driven by LineInSpectrumService
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Rectangle = System.Windows.Shapes.Rectangle;
using KSRotation.Services;
using Lyracist.Shared;

namespace KSRotation.Controls
{
    /// <summary>
    /// Draws live frequency bars across the bottom of a screen. Costs nothing while collapsed: the
    /// per-frame render hook is attached only while the overlay is visible.
    /// </summary>
    public sealed class SpectrumBarsOverlay : Canvas
    {
        private const int BarCount = 48;

        public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
            nameof(IsActive), typeof(bool), typeof(SpectrumBarsOverlay),
            new PropertyMetadata(false, (d, _) => ((SpectrumBarsOverlay)d).Refresh()));

        /// <summary>Whether this screen should currently show the bars (per-screen setting).</summary>
        public bool IsActive
        {
            get => (bool)GetValue(IsActiveProperty);
            set => SetValue(IsActiveProperty, value);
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
        private bool _hooked;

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
            ApplyStyle();

            Loaded += (_, _) => Refresh();
            Unloaded += (_, _) => Unhook();
        }

        private void Refresh()
        {
            if (IsActive)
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
            if (_hooked) return;
            LineInSpectrumService.Instance.StyleChanged += ApplyStyle;
            ApplyStyle();
            CompositionTarget.Rendering += OnRendering;
            _hooked = true;
        }

        private void Unhook()
        {
            if (!_hooked) return;
            LineInSpectrumService.Instance.StyleChanged -= ApplyStyle;
            CompositionTarget.Rendering -= OnRendering;
            _hooked = false;
        }

        private void OnRendering(object? sender, EventArgs e)
        {
            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 0 || height <= 0) return;

            Opacity = LineInSpectrumService.Instance.Opacity;
                string style = LineInSpectrumService.Instance.Style;
            float[] bands = LineInSpectrumService.Instance.GetBands(BarCount);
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

        // Re-colours every bar from the shared theme (changed live from Settings).
        private void ApplyStyle()
        {
            string style = LineInSpectrumService.Instance.Style;
            for (int i = 0; i < BarCount; i++)
            {
                var brush = SpectrumBarStyles.GetBarBrush(style, i, BarCount);
                brush.Freeze();
                _bars[i].Fill = brush;
            }
        }

    }
}
