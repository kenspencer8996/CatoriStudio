using System.Windows;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneItemPropertiesWindow
{
    private string? workingImagePath;

    private void EditImage_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            string path = workingImagePath ?? SceneItemImageEditing.CreateWorkingCopy(imageStore, item.ImagePath);
            if (PaintNetImageEditor.Open(this, path))
            {
                workingImagePath = path;
                item.SceneImagePath = path;
                item.ImagePath = path;
                SceneItemSizePreview.ImagePath = path;
                ScenePropertiesError.Text = "Save the image in Paint.NET, return here, then save these scene properties to keep the scene image.";
            }
        }
        catch (Exception exception)
        {
            ScenePropertiesError.Text = "Cannot open Paint.NET: " + exception.Message;
        }
    }

    private void ReloadImage_Click(object sender, RoutedEventArgs e)
    {
        SceneItemSizePreview.ReloadImage();
    }
}
