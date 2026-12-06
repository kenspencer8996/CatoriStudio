using ViewDesignerUserControls.ViewModels;
namespace ViewDesignerUserControls.Controllers;
public partial class ViewDesignerViewController
{
    public static bool IsPathPointHandleSource(System.Windows.DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is System.Windows.Shapes.Ellipse { Tag: PathNodeDragInfo })
            {
                return true;
            }
            source = source is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D
                ? System.Windows.Media.VisualTreeHelper.GetParent(source) : System.Windows.LogicalTreeHelper.GetParent(source);
        }
        return false;
    }
    public int PathHandleLayer(SceneGeometryViewModel item, bool selected)
    {
        long value = selected ? sceneGeometrys.Where(candidate => candidate.SceneId == item.SceneId).Select(candidate => candidate.ZIndex).DefaultIfEmpty(item.ZIndex).Max() : item.ZIndex;
        return ViewDesignerUserControls.Objects.CanvasHelper.OffsetCanvasZ(ViewDesignerUserControls.Objects.CanvasHelper.ToCanvasZ(value), 2);
    }
    public bool IsDrawingForNavigation => _isDrawingEnabled;
    public void ChangeSelectedLayer(bool bringToFront)
    {
        if (_view.LayoutItemsComboBox.SelectedItem is not SceneGeometryViewModel selected)
        {
            return;
        }
        ChangeLayoutLayer(selected, bringToFront);
    }
    private void ChangeLayoutLayer(SceneGeometryViewModel selected, bool bringToFront)
    {
        var items = sceneGeometrys.Where(item => item.SceneId == selected.SceneId).OrderBy(item => item.ZIndex).ToList();
        items.Remove(selected);
        if (bringToFront)
        {
            items.Add(selected);
        }
        else
        {
            items.Insert(0, selected);
        }
        // Compact ranks keep ordering representable by WPF, with room for path labels and handles.
        for (int index = 0; index < items.Count; index++)
        {
            SetLayoutZIndex(items[index], (long)index * 10);
        }
        RefreshPathSelectionStyles();
    }
}
