// Created on Dec 4, 2026 @ 12:38:00 -> Code-behind for ContestantDrawView supporting Enter-key quick applicant addition
using System.Windows.Controls;
using System.Windows.Input;
using DealOrNoDeal.ViewModels;

namespace DealOrNoDeal.Views;

public partial class ContestantDrawView : UserControl
{
    public ContestantDrawView()
    {
        InitializeComponent();
    }

    private void OnManualNameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is ContestantDrawViewModel vm)
        {
            vm.AddApplicant();
            e.Handled = true;
        }
    }
}
