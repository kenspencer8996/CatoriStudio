using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private WorldSelectionHighlightController selectionHighlights = null!;

    private void InitializeSelectionHighlights()
    {
        selectionHighlights = new WorldSelectionHighlightController(this,
            (GroupModel3D)FindResource("WorldSelectionHighlights"),
            (LineGeometryModel3D)FindResource("WorldSelectionOutlineLines"));
        selectionHighlights.Attach(EditorViewer);
    }

    private void RefreshSelectionHighlights()
    {
        selectionHighlights?.Refresh();
    }
}
