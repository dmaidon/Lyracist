// Created on Dec 8, 2026 @ 12:37:00 -> Multi-monitor Display ViewModel for Family Feud
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FamilyFeud.Models;
using FamilyFeud.Services;
using Lyracist.Shared;

namespace FamilyFeud.ViewModels;

public partial class SelectableMonitor : ObservableObject
{
    public required MonitorInfo Info { get; init; }
    [ObservableProperty] private bool _isSelected;
    public string DisplayName => $"Monitor {Info.Index + 1}{(Info.IsPrimary ? " (Primary)" : "")} — {Info.Width}×{Info.Height}";
}

public partial class DisplayViewModel : ObservableObject
{
    private readonly FeudDisplayManager _displayManager;
    private readonly IFamilyFeudDatabaseService _db;
    private readonly FeudSettings _settings;
    private readonly Action<string> _notify;

    public ObservableCollection<SelectableMonitor> Monitors { get; } = [];

    public DisplayViewModel(
        FeudDisplayManager displayManager,
        IFamilyFeudDatabaseService db,
        FeudSettings settings,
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
        var list = FeudDisplayManager.GetMonitors();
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
        _notify(count > 0 ? $"Projected Audience Display to {count} monitor(s)." : "No monitors available.");
    }

    [RelayCommand]
    private void CloseDisplays()
    {
        _displayManager.CloseAll();
        _notify("Closed Audience Display.");
    }
}
