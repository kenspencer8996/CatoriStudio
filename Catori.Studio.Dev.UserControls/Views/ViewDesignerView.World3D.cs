using ModelDesignerSharpDX.Views;

namespace ViewDesignerUserControls.Views;

public partial class ViewDesignerView
{
    public ModelWorldSharpDXUC? ActiveWorld3D => Scene3DPreview.Visibility == System.Windows.Visibility.Visible
        ? Scene3DPreview.WorldEditor : World3DHost.Visibility == System.Windows.Visibility.Visible ? World3D : null;

    public ModelWorldSharpDXUC World3D => (ModelWorldSharpDXUC)(World3DHost.Content ??= FindResource("ViewWorldEditor"));
}
