using System.Windows;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    internal List<SceneGeometryViewModel> SceneHotspots => sceneGeometrys
        .Where(item => item.SceneId == _activeScene?.LayoutSceneId && item.MajorItemType == "Hotspot")
        .OrderBy(item => item.ItemName).ToList();

    internal void NewHotspot()
    {
        if (_activeScene == null)
        {
            return;
        }
        if (_isDrawingEnabled)
        {
            StopDrawing();
        }
        var hotspot = SceneHotspotSelection.Create(_locationId, _activeScene.LayoutSceneId, sceneGeometrys);
        hotspot.SceneGeometryId = viewDesignerRepository.InsertSceneGeometry(hotspot.ToEntity());
        sceneGeometrys.Add(hotspot);
        SelectHotspot(hotspot);
        _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count;
        StartDrawing();
        MarkDirty();
    }

    internal void SelectHotspot(SceneGeometryViewModel hotspot)
    {
        if (!SceneHotspots.Contains(hotspot))
        {
            return;
        }
        if (_isDrawingEnabled && !ReferenceEquals(_selectedGeometry, hotspot))
        {
            StopDrawing();
        }
        _view.LayoutItemsComboBox.SelectedItem = hotspot;
        SetSceneGeometry(hotspot);
    }

    internal void DeleteSelectedHotspot()
    {
        if (_selectedGeometry is { MajorItemType: "Hotspot" } hotspot)
        {
            if (_isDrawingEnabled)
            {
                StopDrawing();
            }
            DeleteLayoutItem(hotspot);
        }
    }

    private bool TryOpenHotspotMenu(Point point)
    {
        var hotspot = SceneHotspotSelection.FindAt(SceneHotspots, point);
        if (hotspot == null)
        {
            return false;
        }
        SelectHotspot(hotspot);
        var menu = _view.DesignCanvas.ContextMenu;
        menu.PlacementTarget = _view.DesignCanvas;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
        return true;
    }
}
