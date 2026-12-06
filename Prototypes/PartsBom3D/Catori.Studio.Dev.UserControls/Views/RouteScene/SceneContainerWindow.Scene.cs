using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.UserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private Action<long>? deleteGeometry;
    private Action? cancelSceneDrawing;

    public void SetDrawingInstruction(string message)
    {
        ContainerStatus.Text = message;
    }

    private void RestoreTreeSelection(List<SceneContainerTreeNode> nodes, long containerId, long geometryId)
    {
        var path = FindTreeSelectionPath(nodes, containerId, geometryId);
        if (path == null)
        {
            return;
        }
        refreshing = true;
        try
        {
            ItemsControl parent = ContainerTree;
            TreeViewItem? selectedRow = null;
            foreach (var node in path)
            {
                parent.UpdateLayout();
                if (parent.ItemContainerGenerator.ContainerFromItem(node) is not TreeViewItem row)
                {
                    return;
                }
                row.IsExpanded = true;
                row.UpdateLayout();
                selectedRow = row;
                parent = row;
            }
            if (selectedRow != null)
            {
                selectedRow.IsSelected = true;
            }
        }
        finally
        {
            refreshing = false;
        }
        RefreshDrawingToolbar();
    }
    public void AttachScene(Canvas canvas, Action<long> deleteItem, Action cancelDrawing)
    {
        deleteGeometry = deleteItem;
        cancelSceneDrawing = cancelDrawing;
        var parent = (Panel)canvas.Parent;
        int index = parent.Children.IndexOf(canvas);
        object context = canvas.DataContext;
        parent.Children.Remove(canvas);
        ContainerSceneHost.Content = canvas;
        canvas.DataContext = context;
        UpdateSceneZoom();
        Closed += (_, _) =>
        {
            cancelDrawing();
            ContainerSceneHost.Content = null;
            parent.Children.Insert(index, canvas);
        };
    }

    private void EditFeature_Click(object sender, RoutedEventArgs e)
    {
        if (ContainerTree.SelectedItem is SceneContainerTreeNode { IsProduct: true } or SceneContainerTreeNode { IsMaster: true })
        {
            return;
        }
        readyForNextAdd = false;
        if (ContainerTree.SelectedItem is SceneContainerTreeNode { Geometry: { } item })
        {
            creatingChild = false;
            selectGeometry(item.SceneGeometryId);
            ShowChild(item);
            OpenChildEditor();
        }
        else
        {
            var container = containers().FirstOrDefault(item => item.SceneContainerId == selectedId);
            if (container != null)
            {
                ContainerNameInput.Text = container.Name;
            }
            OpenContainerEditor();
        }
        UpdateRepeatNewButton();
    }

    private void DeleteChild_Click(object sender, RoutedEventArgs e)
    {
        if (ContainerTree.SelectedItem is SceneContainerTreeNode { Geometry: { } item })
        {
            Run(() =>
            {
                deleteGeometry?.Invoke(item.SceneGeometryId);
                EditingGeometryId = 0;
            });
        }
    }
}






