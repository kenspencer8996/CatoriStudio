using System.Windows;
using ViewDesignerUserControls.Views;
namespace ViewDesignerUserControls.Controllers;
public partial class ViewDesignerViewController
{
    internal void EditComponentProperties(SceneGeometryViewModel item)
    {
        var edited = SceneGeometryViewModel.FromEntity(item.ToEntity());
        var editor = new SceneGeometryEditView(edited, sceneGeometrys)
        {
            Owner = Window.GetWindow(_view)
        };
        if (editor.ShowDialog() != true)
            return;
        if (editor.DeleteRequested)
        {
            DeleteLayoutItem(item);
            return;
        }
        int index = sceneGeometrys.IndexOf(item);
        if (index < 0)
            return;
        RemoveRenderedItem(item.SceneGeometryId);
        sceneGeometrys[index] = edited;
        PlayALayout(edited);
        _view.LayoutItemsComboBox.SelectedItem = edited;
        _view.RefreshPartAssignmentIndicators();
        MarkDirty();
    }
}
