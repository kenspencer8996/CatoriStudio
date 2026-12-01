using System.Windows.Controls;
using System.Text.Json;
using System.Windows;
using ViewDesignerUserControls.Views;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators.Helpers;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerTool.Objects.Data;
namespace ViewDesignerUserControls.Controllers;
public partial class ViewDesignerViewController
{
    private void AddComponentMovementMenuItems(ContextMenu menu)
    {
        var movementMenu = (ContextMenu)_view.FindResource("ComponentImageContextMenu");
        for (int index = 0; index < 3; index++)
        {
            var entry = movementMenu.Items[0];
            movementMenu.Items.RemoveAt(0);
            menu.Items.Insert(index, entry);
        }
    }

    internal string GetComponentMovementDescription(SceneGeometryViewModel item)
    {
        long? id = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId;
        return item.ItemName + "\nMovement path: " + (sceneGeometrys.FirstOrDefault(path => path.SceneGeometryId == id)?.ItemName ?? "Not assigned");
    }
    internal void AssignComponentMovementPath(SceneGeometryViewModel item)
    {
        var editor = new ComponentMovementPathView(item.ItemName, sceneGeometrys.Where(UIHelper.IsPlayablePath),
            LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId)
        {
            Owner = Window.GetWindow(_view)
        };
        if (editor.ShowDialog() == true) SetComponentMovementPath(item, editor.SelectedPathId);
    }
    internal void SetComponentMovementPath(SceneGeometryViewModel item, long? pathId)
    {
        if (pathId.HasValue && sceneGeometrys.Any(other => !ReferenceEquals(other, item)
            && LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(other)?.TaxiPathLayoutItemId == pathId))
        {
            StudioMessageBox.Show("That movement path is already assigned to another placed component. Disconnect it first.", "Assign Movement Path");
            return;
        }
        player.StopProductLines();
        var metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item);
        if (metadata == null) return;
        item.MetadataJson = JsonSerializer.Serialize(metadata with { TaxiPathLayoutItemId = pathId });
        viewDesignerRepository.UpdateSceneGeometry(item.ToEntity());
        PlayALayout(item);
        _view.LayoutItemsComboBox.SelectedItem = item;
        _view.CurrentProductionEnumText.ToolTip = GetComponentMovementDescription(item);
        MarkDirty();
    }
    internal async void StartComponentMovement(SceneGeometryViewModel item)
    {
        long? id = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item)?.TaxiPathLayoutItemId;
        var path = sceneGeometrys.FirstOrDefault(candidate => candidate.SceneGeometryId == id && UIHelper.IsPlayablePath(candidate));
        if (path == null)
        {
            StudioMessageBox.Show("Choose Assign Movement Path first.", "Start Component");
            return;
        }
        var airplane = _view.DesignCanvas.Children.OfType<CatoriUCLibrary.Views.AirplaneUC>()
            .FirstOrDefault(control => ReferenceEquals(control.Tag, item));
        if (airplane != null)
            await airplane.StartEnginesAsync();
        player.RunSelectedProductLine(path, sceneGeometrys);
    }
    internal void DeleteComponent(SceneGeometryViewModel item)
    {
        player.StopProductLines();
        DeleteLayoutItem(item);
    }
}
