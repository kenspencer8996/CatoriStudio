using System.Windows;
using Catori.Studio.Dev.UserControls.Objects;

namespace ViewDesignerTool.Views;

public partial class MasterPlaceableItemEditWindow
{
    private void EditImage_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string path = selectedImagePath ?? store.ResolvePath(item.ImagePath);
            if (PaintNetImageEditor.Open(this, path))
            {
                MasterItemEditorStatusText.Text = "Save the image in Paint.NET, then return here to refresh both previews.";
            }
        }
        catch (Exception exception)
        {
            MasterItemEditorStatusText.Text = "Cannot open Paint.NET: " + exception.Message;
        }
    }

    private void ReloadImage_Click(object sender, RoutedEventArgs e)
    {
        TryPreview(selectedImagePath ?? store.ResolvePath(item.ImagePath));
    }
}
