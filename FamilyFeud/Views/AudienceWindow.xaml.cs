// Created on Dec 8, 2026 @ 12:42:00 -> AudienceWindow code-behind (Esc exits fullscreen/closes)
using System.Windows;
using System.Windows.Input;

namespace FamilyFeud.Views;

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
