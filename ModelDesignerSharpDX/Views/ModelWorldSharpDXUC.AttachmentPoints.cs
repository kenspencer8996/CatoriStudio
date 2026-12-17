using System.Windows;
using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private void WorldAttachmentPoints_Click(object sender, RoutedEventArgs e)
    {
        AttachmentPointEditorController.Open(this);
    }
}
