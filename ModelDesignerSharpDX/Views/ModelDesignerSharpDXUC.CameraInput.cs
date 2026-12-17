using System.Windows;
using System.Windows.Input;
using ModelDesignerSharpDX.Services;

namespace ModelDesignerSharpDX.Views;

public partial class ModelDesignerSharpDXUC
{
    private void Camera_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!disposed && !e.Handled && !SceneDeleteInput.IsEditingText())
        {
            e.Handled = camera.HandleKey(e.Key, Keyboard.Modifiers);
        }
    }
    private void Camera_Changed(object? sender, RoutedEventArgs e)
    {
        if (!disposed)
        {
            camera?.UpdateClipping();
        }
    }
}
