using Catori.Studio.Dev.UserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private void SelectMasterNode()
    {
        selectedId = 0;
        EditingGeometryId = 0;
        highlight(null);
        containerEditor.Hide();
        childEditor.Hide();
        RefreshDrawingToolbar();
        ContainerStatus.Text = "Right-click Scene and choose New container, or use the + button.";
    }

    private static List<SceneContainerTreeNode>? FindTreeSelectionPath(IEnumerable<SceneContainerTreeNode> nodes, long containerId, long geometryId)
    {
        foreach (var node in nodes)
        {
            bool matches = geometryId != 0 ? node.Geometry?.SceneGeometryId == geometryId
                : containerId != 0 ? node.Container?.SceneContainerId == containerId : node.IsMaster;
            if (matches)
            {
                return [node];
            }
            if (FindTreeSelectionPath(node.Children, containerId, geometryId) is { } childPath)
            {
                childPath.Insert(0, node);
                return childPath;
            }
        }
        return null;
    }
}
