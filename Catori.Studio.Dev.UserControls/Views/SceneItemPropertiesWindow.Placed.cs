using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneItemPropertiesWindow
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
            SceneItemPlacedImagePathBox.Text = dialog.FileName;
        }
    }

    private void PlacedImagePath_Changed(object sender, TextChangedEventArgs e)
    {
        if (SceneItemSizePreview == null)
        {
            return;
        }
        try
        {
            string path = SceneItemPlacedImagePathBox.Text.Trim();
            SceneItemSizePreview.PlacedImagePath = string.IsNullOrWhiteSpace(path) ? "" : imageStore.ResolvePath(path);
        }
        catch (Exception exception)
        {
            ScenePropertiesError.Text = "Cannot preview placed image: " + exception.Message;
        }
    }
}
