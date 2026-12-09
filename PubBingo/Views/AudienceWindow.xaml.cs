// Created on Dec 9, 2026 @ 12:32:00 -> AudienceWindow code-behind (Esc restores normal window state without closing live show screen)
using System.Windows;
using System.Windows.Input;

namespace PubBingo.Views;

public partial class AudienceWindow : Window
{
    public AudienceWindow()
    {
        InitializeComponent();
    }

    private void OnKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            WindowState = WindowState.Normal;
        }
    }
}
