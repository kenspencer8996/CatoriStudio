using System.Windows;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class GenerationReportWindow : Window
{
    public GenerationReportWindow(string report)
        : this(report, "Generation report")
    {
    }

    public GenerationReportWindow(string report, string title)
    {
        InitializeComponent();
        Title = title;
        ReportIntroductionTextBlock.Text = title + " — select text and press Ctrl+C, or use Copy all.";
        GenerationReportTextBox.Text = report;
    }

    public static void ShowReport(string report)
    {
        var window = new GenerationReportWindow(report);
        window.ShowDialog();
    }

    private void CopyAll_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(GenerationReportTextBox.Text);
            GenerationReportCopyStatus.Text = "Copied.";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            GenerationReportCopyStatus.Text = "Clipboard is busy. Try again or select text and press Ctrl+C.";
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
