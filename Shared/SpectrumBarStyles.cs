// Edited on Dec 19, 2026 -> Add mirrored and center-out bar layouts (new style names + layout helpers)
using System;
using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;

namespace Lyracist.Shared;

/// <summary>How a bar style arranges its bars on screen.</summary>
public enum SpectrumLayout
{
    /// <summary>Bars grow upward from the bottom edge, bass on the left.</summary>
    Bottom,
    /// <summary>Bars grow up and down from the horizontal centre line, bass on the left.</summary>
    Mirrored,
    /// <summary>Bars grow upward from the bottom with bass in the middle and highs at both edges.</summary>
    CenterOut
}

/// <summary>The synth bar color themes shared by Lyracist's lyrics screen and KSRotation's screens.</summary>
public static class SpectrumBarStyles
{
    public const string Default = "Neon Sunset";

    public static readonly string[] Names =
    [
        "Neon Sunset",
        "Cyberpunk",
        "Emerald Pulse",
        "Solar Flare",
        "Electric Blue",
        "Rainbow Spectrum",
        "Monochrome Glow",
        MirroredPrefix + "Neon Sunset",
        MirroredPrefix + "Rainbow Spectrum",
        CenterOutPrefix + "Cyberpunk",
        CenterOutPrefix + "Solar Flare"
    ];

    private const string MirroredPrefix = "Mirrored ";
    private const string CenterOutPrefix = "Center-Out ";

    /// <summary>The bar arrangement for a style name (colour themes without a prefix use <see cref="SpectrumLayout.Bottom"/>).</summary>
    public static SpectrumLayout GetLayout(string? style)
    {
        string n = Normalize(style);
        if (n.StartsWith(MirroredPrefix, StringComparison.Ordinal)) return SpectrumLayout.Mirrored;
        if (n.StartsWith(CenterOutPrefix, StringComparison.Ordinal)) return SpectrumLayout.CenterOut;
        return SpectrumLayout.Bottom;
    }

    /// <summary>
    /// The 0..1 value drawn in on-screen slot <paramref name="slot"/> (0 = leftmost). Center-out puts the lowest
    /// frequencies in the middle (taking the louder of each neighbouring pair of bands) and the highest at the edges.
    /// </summary>
    public static float SlotValue(SpectrumLayout layout, float[] values, int slot)
    {
        if (layout != SpectrumLayout.CenterOut)
        {
            return slot < values.Length ? values[slot] : 0f;
        }

        int d = (int)Math.Abs(slot - ((values.Length - 1) / 2.0));
        int lo = d * 2;
        float a = lo < values.Length ? values[lo] : 0f;
        float b = lo + 1 < values.Length ? values[lo + 1] : 0f;
        return Math.Max(a, b);
    }

    /// <summary>Normalises a saved style name: unknown or empty values fall back to <see cref="Default"/>.</summary>
    public static string Normalize(string? style) =>
        Array.Find(Names, n => n.Equals(style, StringComparison.OrdinalIgnoreCase)) ?? Default;

    /// <summary>Builds the (unfrozen) bottom-to-top gradient for one bar. Only "Rainbow Spectrum" varies per bar.</summary>
    public static Brush GetBarBrush(string style, int barIndex, int totalBars)
    {
        string normalized = Normalize(style);
        bool mirrored = normalized.StartsWith(MirroredPrefix, StringComparison.Ordinal);
        string theme = normalized.StartsWith(MirroredPrefix, StringComparison.Ordinal) ? normalized[MirroredPrefix.Length..]
            : normalized.StartsWith(CenterOutPrefix, StringComparison.Ordinal) ? normalized[CenterOutPrefix.Length..]
            : normalized;
        Brush brush = BuildThemeBrush(theme, barIndex, totalBars);
        return mirrored ? Symmetric(theme, barIndex, totalBars) : brush;
    }

    // Mirrored bars are centred on a line, so the bottom-to-top gradient is folded: base colour at the centre, tip colour at both ends.
    private static LinearGradientBrush Symmetric(string theme, int barIndex, int totalBars)
    {
        var src = (LinearGradientBrush)BuildThemeBrush(theme, barIndex, totalBars);
        Color baseColor = src.GradientStops[0].Color;
        Color tip = src.GradientStops[^1].Color;
        return new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            {
                new GradientStop(tip, 0.0),
                new GradientStop(baseColor, 0.5),
                new GradientStop(tip, 1.0)
            }
        };
    }

    private static Brush BuildThemeBrush(string theme, int barIndex, int totalBars)
    {
        return theme switch
        {
            "Cyberpunk" => Gradient(Rgb(0, 240, 255), Rgb(121, 40, 202), Rgb(255, 0, 127)),          // Cyan, Violet, Fuchsia
            "Emerald Pulse" => Gradient(Rgb(6, 95, 70), Rgb(16, 185, 129), Rgb(132, 204, 22)),       // Dark Emerald, Jade, Neon Lime
            "Solar Flare" => Gradient(Rgb(220, 38, 38), Rgb(245, 158, 11), Rgb(253, 224, 71)),       // Crimson, Amber, Gold
            "Electric Blue" => Gradient(Rgb(30, 58, 138), Rgb(2, 132, 199), Rgb(103, 232, 249)),     // Deep Navy, Azure, Ice Cyan
            "Monochrome Glow" => Gradient(Rgb(51, 65, 85), Rgb(148, 163, 184), Rgb(255, 255, 255)),  // Slate, Silver, White
            "Rainbow Spectrum" => RainbowBar(barIndex, totalBars),
            _ => Gradient(Rgb(37, 99, 235), Rgb(168, 85, 247), Rgb(236, 72, 153)),                   // Neon Sunset: Blue, Purple, Pink
        };
    }

    private static LinearGradientBrush RainbowBar(int barIndex, int totalBars)
    {
        double hue = totalBars > 1 ? barIndex / (double)(totalBars - 1) * 300.0 : 0;
        return new LinearGradientBrush
        {
            StartPoint = new Point(0, 1),
            EndPoint = new Point(0, 0),
            GradientStops =
            {
                new GradientStop(HsvToRgb(hue, 0.9, 0.9), 0.0),
                new GradientStop(HsvToRgb(hue, 0.4, 1.0), 1.0)
            }
        };
    }

    private static LinearGradientBrush Gradient(Color bottom, Color middle, Color top) => new()
    {
        StartPoint = new Point(0, 1),
        EndPoint = new Point(0, 0),
        GradientStops =
        {
            new GradientStop(bottom, 0.0),
            new GradientStop(middle, 0.5),
            new GradientStop(top, 1.0)
        }
    };

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgb(r, g, b);

    private static Color HsvToRgb(double h, double s, double v)
    {
        int hi = (int)Math.Floor(h / 60.0) % 6;
        double f = h / 60.0 - Math.Floor(h / 60.0);
        byte vByte = (byte)(v * 255);
        byte p = (byte)(v * (1 - s) * 255);
        byte q = (byte)(v * (1 - f * s) * 255);
        byte t = (byte)(v * (1 - (1 - f) * s) * 255);

        return hi switch
        {
            0 => Color.FromRgb(vByte, t, p),
            1 => Color.FromRgb(q, vByte, p),
            2 => Color.FromRgb(p, vByte, t),
            3 => Color.FromRgb(p, q, vByte),
            4 => Color.FromRgb(t, p, vByte),
            _ => Color.FromRgb(vByte, p, q)
        };
    }
}
