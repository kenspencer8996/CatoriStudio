using System.Windows;

namespace ViewDesignerUserControls.Views;

public partial class SaveLayoutOptionsDialog : Window
{
    private static bool _lastExportToGame;

    public SaveLayoutOptionsDialog()
    {
        InitializeComponent();
        ExportToGameCheckBox.IsChecked = _lastExportToGame;
    }

    public bool ExportToGame => ExportToGameCheckBox.IsChecked == true;

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        _lastExportToGame = ExportToGame;
        DialogResult = true;
    }
}
