// Edited on Dec 5, 2026 @ 16:30:00 -> Add F9 shortcut to remove the lit dollar badge
using System.Windows;
using System.Windows.Input;
using DealOrNoDeal.ViewModels;

namespace DealOrNoDeal.Views;

public partial class GameHostView : UserControl
{
    public GameHostView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private Window? _hostWindow;

    // Hooked on the window so F9 works wherever focus is while the Host Console is showing
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _hostWindow = Window.GetWindow(this);
        if (_hostWindow != null) _hostWindow.PreviewKeyDown += OnHostKeyDown;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow != null) _hostWindow.PreviewKeyDown -= OnHostKeyDown;
        _hostWindow = null;
    }

    private void OnHostKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F9 && !e.IsRepeat && DataContext is GameHostViewModel { AudienceVm.IsAwaitingBadgeClear: true } vm)
        {
            vm.ClearPendingBadgeCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnContestantNameLostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is GameHostViewModel vm)
        {
            vm.NormalizeContestantName();
        }
    }

    private void OnContestantNameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is GameHostViewModel vm)
        {
            vm.NormalizeContestantName();
        }
    }
}
