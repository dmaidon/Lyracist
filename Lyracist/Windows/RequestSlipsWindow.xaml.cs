// Edited on Nov 28, 2026 @ 19:00:00 -> Use shared request slips generate logic
using System.Windows;
using Lyracist.Shared;

namespace Lyracist.Windows;

public partial class RequestSlipsWindow : Window
{
    public RequestSlipsWindow(string defaultVenue, string defaultDj, string? portalUrl)
    {
        InitializeComponent();

        VenueTextBox.Text = string.IsNullOrWhiteSpace(defaultVenue) ? "Karaoke Night" : defaultVenue;
        DjTextBox.Text = string.IsNullOrWhiteSpace(defaultDj) ? "Guest DJ" : defaultDj;
        PortalUrlTextBox.Text = portalUrl ?? string.Empty;
        IncludeQrCheckBox.IsChecked = !string.IsNullOrWhiteSpace(portalUrl);

        Loaded += (_, _) =>
        {
            Topmost = true;
            Activate();
            VenueTextBox.Focus();
            VenueTextBox.SelectAll();
        };
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void GeneratePdfButton_Click(object sender, RoutedEventArgs e)
    {
        if (PromoPrintUtility.TryGenerateAndOpenRequestSlips(VenueTextBox.Text, DjTextBox.Text, PortalUrlTextBox.Text,
                LayoutComboBox.SelectedIndex, IncludeQrCheckBox.IsChecked == true))
        {
            Close();
        }
    }
}
