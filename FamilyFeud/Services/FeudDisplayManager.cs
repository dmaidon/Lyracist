// Edited on Dec 8, 2026 @ 14:50:00 -> Position borderless AudienceWindow directly on target monitor via FillArea before and after Show()
using System.Windows;
using FamilyFeud.ViewModels;
using FamilyFeud.Views;
using Lyracist.Shared;

namespace FamilyFeud.Services;

public sealed class FeudDisplayManager : IDisposable
{
    private readonly AudienceDisplayViewModel _audienceVm;
    private readonly List<AudienceWindow> _windows = [];

    public event EventHandler? DisplayStateChanged;
    public bool HasActiveDisplays => _windows.Count > 0;

    public FeudDisplayManager(AudienceDisplayViewModel audienceVm)
    {
        _audienceVm = audienceVm;
    }

    public static IReadOnlyList<MonitorInfo> GetMonitors() => MonitorEnumerator.GetMonitors();

    public int OpenSelectedMonitors(IReadOnlyCollection<string> selectedDeviceNames)
    {
        CloseAll();
        var monitors = MonitorEnumerator.GetMonitors();
        if (monitors.Count == 0) return 0;

        var targets = monitors.Where(m => selectedDeviceNames.Contains(m.DeviceName)).ToList();
        if (targets.Count == 0)
        {
            targets.Add(monitors.FirstOrDefault(m => !m.IsPrimary) ?? monitors[0]);
        }

        foreach (var mon in targets)
        {
            var bounds = new System.Drawing.Rectangle(mon.X, mon.Y, mon.Width, mon.Height);
            var win = new AudienceWindow { DataContext = _audienceVm };
            win.Closed += (_, _) =>
            {
                _windows.Remove(win);
                DisplayStateChanged?.Invoke(this, EventArgs.Empty);
            };
            WindowPositioner.FillArea(win, bounds);
            _windows.Add(win);
            win.Show();
            WindowPositioner.FillArea(win, bounds);
        }

        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
        return _windows.Count;
    }

    public void CloseAll()
    {
        foreach (var w in _windows.ToList())
        {
            try { w.Close(); } catch { }
        }
        _windows.Clear();
        DisplayStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => CloseAll();
}
