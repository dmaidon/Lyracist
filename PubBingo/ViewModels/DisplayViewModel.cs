// Edited on Dec 9, 2026 @ 12:40:00 -> Disambiguate System.Windows.HorizontalAlignment in IdentifyMonitors overlay
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyracist.Shared;
using PubBingo.Models;
using PubBingo.Services;

namespace PubBingo.ViewModels;

public partial class SelectableMonitor : ObservableObject
{
    public required MonitorInfo Info { get; init; }
    [ObservableProperty] private bool _isSelected;
    public string DisplayName => $"Monitor {Info.Index + 1}{(Info.IsPrimary ? " (Primary)" : "")} — {Info.Width}×{Info.Height}";
}

public partial class DisplayViewModel : ObservableObject
{
    private readonly BingoDisplayManager _displayManager;
    private readonly IPubBingoDatabaseService _db;
    private readonly BingoSettings _settings;
    private readonly Action<string> _notify;

    public ObservableCollection<SelectableMonitor> Monitors { get; } = [];

    public DisplayViewModel(
        BingoDisplayManager displayManager,
        IPubBingoDatabaseService db,
        BingoSettings settings,
        Action<string> notify)
    {
        _displayManager = displayManager;
        _db = db;
        _settings = settings;
        _notify = notify;
        RefreshMonitors();
    }

    [RelayCommand]
    public void RefreshMonitors()
    {
        Monitors.Clear();
        var list = BingoDisplayManager.GetMonitors();
        foreach (var m in list)
        {
            bool selected = _settings.SelectedMonitorDeviceNames.Contains(m.DeviceName)
                || (_settings.SelectedMonitorDeviceNames.Count == 0 && !m.IsPrimary);
            Monitors.Add(new SelectableMonitor { Info = m, IsSelected = selected });
        }
    }

    [RelayCommand]
    private void ProjectToSelected()
    {
        var selected = Monitors.Where(m => m.IsSelected).Select(m => m.Info.DeviceName).ToList();
        _settings.SelectedMonitorDeviceNames = selected;
        _db.SaveSettings(_settings);

        int count = _displayManager.OpenSelectedMonitors(selected);
        _notify(count > 0 ? $"Projected Pub Bingo Board to {count} monitor(s)." : "No monitors available.");
    }

    [RelayCommand]
    private void IdentifyMonitors()
    {
        var list = BingoDisplayManager.GetMonitors();
        if (list.Count == 0) return;

        var overlays = new List<Window>();
        foreach (var m in list)
        {
            var win = new Window
            {
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = System.Windows.Media.Brushes.Transparent,
                Topmost = true,
                ShowInTaskbar = false,
                Width = 340,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Content = new Border
                {
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(238, 17, 24, 39)),
                    BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 158, 11)),
                    BorderThickness = new Thickness(4),
                    CornerRadius = new CornerRadius(20),
                    Child = new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = $"{m.Index + 1}",
                                FontSize = 76,
                                FontWeight = FontWeights.Black,
                                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(253, 224, 71)),
                                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                            },
                            new TextBlock
                            {
                                Text = m.IsPrimary ? "PRIMARY DISPLAY" : $"MONITOR {m.Index + 1} ({m.Width}×{m.Height})",
                                FontSize = 14,
                                FontWeight = FontWeights.Bold,
                                Foreground = System.Windows.Media.Brushes.White,
                                HorizontalAlignment = System.Windows.HorizontalAlignment.Center
                            }
                        }
                    }
                }
            };
            var bounds = new System.Drawing.Rectangle(m.X + (m.Width - 340) / 2, m.Y + (m.Height - 200) / 2, 340, 200);
            WindowPositioner.FillArea(win, bounds);
            win.Show();
            overlays.Add(win);
        }

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            foreach (var o in overlays)
            {
                try { o.Close(); } catch { }
            }
        };
        timer.Start();
        _notify($"Flashed monitor numbers across {list.Count} display(s).");
    }

    [RelayCommand]
    private void CloseDisplays()
    {
        _displayManager.CloseAll();
        _notify("Closed Audience Display.");
    }
}
