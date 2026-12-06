using System.Globalization;
using System.Windows;

namespace ViewDesignerUserControls.Views;

public partial class TicketKioskSettingsWindow : Window
{
    public TicketKioskSettingsWindow(string destination, decimal cost, double width = 220, double height = 280)
    {
        InitializeComponent();
        KioskWidthTextBox.Text = width.ToString("0.###", CultureInfo.InvariantCulture);
        KioskHeightTextBox.Text = height.ToString("0.###", CultureInfo.InvariantCulture);
        DestinationTextBox.Text = destination;
        CostTextBox.Text = cost.ToString("0.00", CultureInfo.InvariantCulture);
    }

    public string Destination
    {
        get;
        private set;
    } = string.Empty;

    public decimal Cost
    {
        get;
        private set;
    }

    public double KioskWidth { get; private set; }
    public double KioskHeight { get; private set; }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(DestinationTextBox.Text))
        {
            StudioStatusService.Report("Enter a destination.", Title, MessageBoxImage.Warning);
            return;
        }
        if (!decimal.TryParse(
                CostTextBox.Text,
                NumberStyles.Currency,
                CultureInfo.InvariantCulture,
                out decimal cost)
            || cost < 0)
        {
            StudioStatusService.Report("Enter a non-negative ticket cost.", Title, MessageBoxImage.Warning);
            return;
        }
        if (!double.TryParse(KioskWidthTextBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double width)
            || !double.TryParse(KioskHeightTextBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double height)
            || !double.TryParse(KioskScaleTextBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double scale)
            || !double.IsFinite(width) || !double.IsFinite(height) || !double.IsFinite(scale)
            || width <= 0 || height <= 0 || scale <= 0
            || !double.IsFinite(width * scale / 100) || !double.IsFinite(height * scale / 100))
        {
            StudioStatusService.Report("Enter positive width, height and scale values.", Title, MessageBoxImage.Warning);
            return;
        }
        KioskWidth = width * scale / 100;
        KioskHeight = height * scale / 100;
        Destination = DestinationTextBox.Text.Trim();
        Cost = cost;
        DialogResult = true;
    }
}
