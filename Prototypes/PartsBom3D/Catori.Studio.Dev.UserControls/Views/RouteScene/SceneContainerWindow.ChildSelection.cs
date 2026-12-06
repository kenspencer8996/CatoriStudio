using System.Windows.Controls;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private bool updatingChildSelection;
    private bool creatingChild;

    private void RefreshChildSelection(bool clearSelection)
    {
        var children = geometry().Where(item => selectedId != 0 && item.SceneContainerId == selectedId).ToList();
        var selected = clearSelection || creatingChild ? null : children.FirstOrDefault(item => item.SceneGeometryId == EditingGeometryId)
            ?? geometry().FirstOrDefault(item => selectedId == 0 && item.SceneGeometryId == EditingGeometryId);
        ContainerExistingItemSelector.IsEnabled = !creatingChild;
        updatingChildSelection = true;
        ContainerExistingItemSelector.ItemsSource = children;
        ContainerExistingItemSelector.SelectedItem = selected;
        ContainerAttachItemSelector.ItemsSource = geometry().Where(item => item.SceneContainerId == null).ToList();
        updatingChildSelection = false;
        if (selected == null)
        {
            EditingGeometryId = 0;
            SaveChildRotationButton.IsEnabled = false;
            if (!creatingChild)
            {
                ChildRotationInput.Text = "0";
                ContainerChildNameInput.Clear();
                childEditor.ChildDescriptionInput.Clear();
            }
        }
        else
        {
            ShowChild(selected);
        }
    }

    internal void ChildSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (updatingChildSelection || creatingChild)
        {
            return;
        }
        if (ContainerExistingItemSelector.SelectedItem is SceneGeometryViewModel item && item.SceneContainerId == selectedId)
        {
            readyForNextAdd = false;
            creatingChild = false;
            ShowChild(item);
        }
        else
        {
            EditingGeometryId = 0;
            SaveChildRotationButton.IsEnabled = false;
            ChildRotationInput.Text = "0";
            ContainerChildNameInput.Clear();
            childEditor.ChildDescriptionInput.Clear();
        }
    }

    private void ShowChild(SceneGeometryViewModel item)
    {
        if (creatingChild)
        {
            return;
        }
        ContainerExistingItemSelector.IsEnabled = true;
        EditingGeometryId = item.SceneGeometryId;
        ChildRotationInput.Text = item.RotationDegrees.ToString();
        SaveChildRotationButton.IsEnabled = rotateChild != null;
        ContainerChildNameInput.Text = item.ItemName;
        childEditor.ChildDescriptionInput.Text = item.Notes ?? "";
        ContainerChildTypeSelector.SelectedItem = item.MajorItemType;
        ContainerChildItemTypeSelector.SelectedItem = item.ItemType;
        RefreshDrawingToolbar();
    }
}




