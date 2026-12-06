using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ViewDesignerTool.Views;

public partial class MasterPlaceableItemEditWindow
{
    private void ChoosePlacedImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose image displayed after placement",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == true)
        {
            MasterItemPlacedImagePathBox.Text = dialog.FileName;
        }
    }

    private void PlacedImagePath_Changed(object sender, TextChangedEventArgs e)
    {
        if (MasterItemSizePreview == null)
        {
            return;
        }
        try
        {
            string path = MasterItemPlacedImagePathBox.Text.Trim();
            MasterItemSizePreview.PlacedImagePath = string.IsNullOrWhiteSpace(path) ? "" : store.ResolvePath(path);
        }
        catch (Exception exception)
        {
            MasterItemEditorStatusText.Text = "Cannot preview placed image: " + exception.Message;
        }
    }
}
