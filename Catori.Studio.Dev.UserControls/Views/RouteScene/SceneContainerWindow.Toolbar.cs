using System.Windows;
using System.Windows.Input;
using Catori.Studio.Dev.UserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private Action<long, string>? drawToolbarGeometry;
    private Func<long, string, bool>? changeActiveDrawingGeometry;
    private bool refreshingDrawingGeometry;
    private string lastUsedGeometry = "Rectangle";

    public void ConfigureDrawingToolbar(Action<long, string> drawGeometry, Func<long, string, bool>? changeGeometry = null)
    {
        drawToolbarGeometry = drawGeometry;
        changeActiveDrawingGeometry = changeGeometry;
        RefreshDrawingToolbar();
    }

    private void RefreshDrawingToolbar()
    {
        var item = geometry().FirstOrDefault(candidate => candidate.SceneGeometryId == EditingGeometryId);
        var container = containers().FirstOrDefault(candidate => candidate.SceneContainerId == selectedId);
        bool masterSelected = selectedId == 0 && EditingGeometryId == 0 && ContainerTree.SelectedItem is SceneContainerTreeNode { IsMaster: true };
        bool hasSelection = item != null || container != null;
        SceneToolbarSelection.Text = item?.ItemName ?? container?.Name ?? (masterSelected ? "Scene" : "Select a container or child");
        SceneToolbarDrawButton.IsEnabled = !creatingChild && (hasSelection || masterSelected);
        SceneToolbarDrawButton.ToolTip = masterSelected ? "New container" : item != null ? "Draw selected child geometry" : "Draw selected container bounds";
        SceneToolbarGeometryPanel.Visibility = item != null || creatingChild ? Visibility.Visible : Visibility.Collapsed;
        if (item != null)
        {
            refreshingDrawingGeometry = true;
            try
            {
                bool hasDrawing = item.CurrentPoints.Count != 0 || !string.IsNullOrWhiteSpace(item.ItemDataJson);
                SceneToolbarGeometrySelector.SelectedItem = hasDrawing && item.ItemType is "Rectangle" or "Polygon" or "Path"
                    ? item.ItemType
                    : lastUsedGeometry;
            }
            finally
            {
                refreshingDrawingGeometry = false;
            }
        }
        if (creatingChild)
        {
            refreshingDrawingGeometry = true;
            SceneToolbarGeometrySelector.SelectedItem = ContainerChildItemTypeSelector.SelectedItem;
            refreshingDrawingGeometry = false;
        }
        UpdateRepeatNewButton();
        SceneToolbarRotationInput.IsEnabled = hasSelection;
        SceneToolbarRotationInput.Text = (item?.RotationDegrees ?? container?.RotationDegrees ?? 0).ToString();
        SceneToolbarRotateButton.IsEnabled = item != null ? rotateChild != null : container != null;
    }

    private void ToolbarGeometry_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (refreshingDrawingGeometry || SceneToolbarGeometrySelector.SelectedItem is not string shape)
        {
            return;
        }
        lastUsedGeometry = shape;
        if (creatingChild || readyForNextAdd && childEditor.IsVisible)
        {
            ContainerChildItemTypeSelector.SelectedItem = shape;
            return;
        }
        if (EditingGeometryId == 0)
        {
            return;
        }
        try
        {
            if (changeActiveDrawingGeometry?.Invoke(EditingGeometryId, shape) == true)
            {
                ContainerStatus.Text = shape == "Rectangle"
                    ? "Drag to draw the child rectangle inside its parent."
                    : "Click to place points inside the parent, then right-click and choose Complete Drawing.";
            }
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = exception.Message;
        }
    }

    private void ToolbarDraw_Click(object sender, RoutedEventArgs e)
    {
        if (creatingChild || readyForNextAdd && childEditor.IsVisible && !string.IsNullOrWhiteSpace(ContainerChildNameInput.Text))
        {
            cancelSceneDrawing?.Invoke();
            ContainerStatus.Text = "Save the new child with a unique name before drawing. The previous item has not been selected for drawing.";
            return;
        }
        if (selectedId == 0 && EditingGeometryId == 0 && ContainerTree.SelectedItem is SceneContainerTreeNode { IsMaster: true })
        {
            New_Click(sender, e);
            return;
        }
        try
        {
            if (EditingGeometryId != 0)
            {
                if (SceneToolbarGeometrySelector.SelectedItem is not string shape || drawToolbarGeometry == null)
                {
                    throw new InvalidOperationException("Choose a geometry type before drawing.");
                }
                lastUsedGeometry = shape;
                drawToolbarGeometry(EditingGeometryId, shape);
            }
            else if (selectedId != 0)
            {
                save(containers().Single(container => container.SceneContainerId == selectedId), true);
            }
            else
            {
                return;
            }
            HideEditorsForDrawing();
            ContainerStatus.Text = "Draw on the scene. Right-click to finish a polygon or path, or cancel container bounds.";
        }
        catch (Exception exception)
        {
            ContainerStatus.Text = exception.Message;
        }
    }

    private void ToolbarRotate_Click(object sender, RoutedEventArgs e)
    {
        if (!double.TryParse(SceneToolbarRotationInput.Text, out double angle) || !double.IsFinite(angle))
        {
            ContainerStatus.Text = "Enter a finite rotation angle in degrees.";
            return;
        }
        if (EditingGeometryId != 0)
        {
            ChildRotationInput.Text = angle.ToString();
            ApplyChildRotation();
        }
        else if (selectedId != 0)
        {
            ContainerRotationInput.Text = angle.ToString();
            Save_Click(sender, e);
        }
    }

    private void ToolbarRotation_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ToolbarRotate_Click(sender, e);
            e.Handled = true;
        }
    }
}



