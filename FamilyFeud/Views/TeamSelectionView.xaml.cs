// Edited on Dec 20, 2026 @ 12:30:00 -> Qualify WPF UserControl and KeyEventArgs to avoid WinForms ambiguity
using System.Windows.Controls;
using System.Windows.Input;
using FamilyFeud.ViewModels;

namespace FamilyFeud.Views;

public partial class TeamSelectionView : System.Windows.Controls.UserControl
{
    public TeamSelectionView()
    {
        InitializeComponent();
    }

    private void ContestantInput_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is TeamSelectionViewModel vm)
        {
            vm.AddContestantCommand.Execute(null);
            e.Handled = true;
        }
    }
}
