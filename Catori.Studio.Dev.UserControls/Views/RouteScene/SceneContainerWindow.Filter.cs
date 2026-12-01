using System.Windows.Controls;
using Catori.Studio.Dev.UserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private void ContainerTreeFilter_TextChanged(object sender, TextChangedEventArgs e)
    {
        Refresh();
    }

    private void ShowContainerTreeItems_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        Refresh();
    }

    private List<SceneContainerTreeNode> ApplyItemVisibility(List<SceneContainerTreeNode> nodes)
    {
        if (ShowContainerTreeItemsCheckBox.IsChecked == true)
        {
            return nodes;
        }
        var visibleNodes = new List<SceneContainerTreeNode>();
        foreach (var node in nodes)
        {
            if (node.IsProduct)
            {
                continue;
            }
            node.Children = ApplyItemVisibility(node.Children);
            visibleNodes.Add(node);
        }
        return visibleNodes;
    }

    private static List<SceneContainerTreeNode> FilterTreeNodes(List<SceneContainerTreeNode> nodes, string filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return nodes;
        }
        var matches = new List<SceneContainerTreeNode>();
        foreach (var node in nodes)
        {
            if (node.IsProduct)
            {
                continue;
            }
            if (node.Label.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(node);
                continue;
            }
            node.Children = FilterTreeNodes(node.Children, filter);
            if (node.Children.Count > 0)
            {
                matches.Add(node);
            }
        }
        return matches;
    }
}
