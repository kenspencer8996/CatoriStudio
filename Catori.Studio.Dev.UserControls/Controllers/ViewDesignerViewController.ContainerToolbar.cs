using Catori.Studio.Dev.UserControls.Views;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private bool ChangeContainerDrawingGeometry(long sceneId, long geometryId, string shape, SceneContainerWindow window)
    {
        DrawContainerToolbarGeometry(sceneId, geometryId, shape, window);
        return true;
    }

    private void DrawContainerToolbarGeometry(long sceneId, long geometryId, string shape, SceneContainerWindow window)
    {
        RequireContainerScene(sceneId);
        var item = sceneGeometrys.Single(candidate => candidate.SceneGeometryId == geometryId);
        if (shape is not ("Rectangle" or "Polygon" or "Path"))
        {
            throw new ArgumentException("Choose Rectangle, Polygon or Path.");
        }
        CancelDrawingSession();
        containerDrawingManager = null;
        drawingChildContainer = null;
        item.ItemType = shape;
        _view.LayoutItemsComboBox.SelectedItem = item;
        SetSceneGeometry(item);
        StartDrawing(item);
        if (item.SceneContainerId is long parentId)
        {
            containerDrawingManager = window;
            drawingChildContainer = sceneContainers.Single(container => container.SceneContainerId == parentId);
        }
        MarkDirty();
    }
}


