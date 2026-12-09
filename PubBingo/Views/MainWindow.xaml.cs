// Created on Dec 9, 2026 @ 12:28:00 -> MainWindow code-behind with Space / F4 / F5 / Ctrl+Z / Ctrl+N host hotkeys
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PubBingo.ViewModels;

namespace PubBingo.Views;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (DataContext is not MainViewModel mainVm || !ReferenceEquals(mainVm.CurrentView, mainVm.GameHostVM))
            return;

        var host = mainVm.GameHostVM;
        bool inTextBox = Keyboard.FocusedElement is System.Windows.Controls.TextBox;

        if (e.Key == Key.F4 || (e.Key == Key.Space && !inTextBox && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.ButtonBase))
        {
            if (host.SelectNumberCommand.CanExecute(null))
            {
                host.SelectNumberCommand.Execute(null);
                e.Handled = true;
            }
        }
        else if (e.Key == Key.F5)
        {
            host.HoldBingoClaimCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Z && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && !inTextBox)
        {
            host.UndoLastActionCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.N && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            host.StartNewGameCommand.Execute(null);
            e.Handled = true;
        }
    }
}
