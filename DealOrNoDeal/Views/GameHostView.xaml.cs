// Edited on Dec 1, 2026 @ 11:22:00 -> Format ContestantName via shared NameFormatting on LostFocus or Enter key
using System.Windows;
using System.Windows.Input;
using DealOrNoDeal.ViewModels;

namespace DealOrNoDeal.Views;

public partial class GameHostView : UserControl
{
    public GameHostView()
    {
        InitializeComponent();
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
