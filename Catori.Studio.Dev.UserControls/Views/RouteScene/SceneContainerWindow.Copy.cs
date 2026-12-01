using System.Windows;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private Func<long, long, long>? copyFeature;

    public void ConfigureCopying(Func<long, long, long> copy)
    {
        copyFeature = copy;
    }

    private void CopyFeature_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (copyFeature == null)
            {
                return;
            }
            cancelSceneDrawing?.Invoke();
            HideEditorsForDrawing();
            readyForNextAdd = false;
            creatingChild = false;
            bool childSelected = EditingGeometryId != 0;
            long id = copyFeature(selectedId, EditingGeometryId);
            if (childSelected)
            {
                EditingGeometryId = id;
                var item = geometry().Single(candidate => candidate.SceneGeometryId == id);
                selectedId = item.SceneContainerId ?? 0;
                Refresh();
                ShowChild(item);
                selectGeometry(id);
            }
            else
            {
                selectedId = id;
                EditingGeometryId = 0;
                var container = containers().Single(candidate => candidate.SceneContainerId == id);
                ResumeAfterDrawing(container, "Copied container and children.");
            }
            ContainerStatus.Text = "Copy created. Drag the blue top handle to move it. Right-click Edit to rename it.";
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = "Copy failed: " + exception.Message;
        }
    }
}
