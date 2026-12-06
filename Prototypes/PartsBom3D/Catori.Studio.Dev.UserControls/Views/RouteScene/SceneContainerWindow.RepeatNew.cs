using System.Windows;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private bool readyForNextAdd;
    private bool hasLastAddAction;
    private bool lastAddWasChild;
    private long lastChildParentId;

    private void UpdateRepeatNewButton()
    {
        bool editingExisting = !readyForNextAdd && (containerEditor.IsVisible && selectedId != 0
            || childEditor.IsVisible && !creatingChild && EditingGeometryId != 0);
        long parentId = selectedId != 0 ? selectedId : lastChildParentId;
        SceneToolbarNewButton.IsEnabled = hasLastAddAction && !editingExisting
            && (!lastAddWasChild || containers().Any(item => item.SceneContainerId == parentId));
        SceneToolbarNewButton.ToolTip = editingExisting ? "Close the current item editor before adding another item."
            : !hasLastAddAction ? "Use New container or New child once, then repeat it here."
            : lastAddWasChild ? "New child in the selected container" : "New container";
        containerEditor.ContainerEditorNewButton.IsEnabled = SceneToolbarNewButton.IsEnabled;
        childEditor.ChildEditorNewButton.IsEnabled = SceneToolbarNewButton.IsEnabled;
        containerEditor.ContainerEditorNewButton.ToolTip = SceneToolbarNewButton.ToolTip;
        childEditor.ChildEditorNewButton.ToolTip = SceneToolbarNewButton.ToolTip;
    }

    private void PrepareNextAdd(string savedName, bool childItem)
    {
        readyForNextAdd = true;
        hasLastAddAction = true;
        lastAddWasChild = childItem;
        lastChildParentId = selectedId;
        var nameInput = childItem ? ContainerChildNameInput : ContainerNameInput;
        nameInput.Clear();
        nameInput.Focus();
        SaveChildRotationButton.IsEnabled = false;
        UpdateRepeatNewButton();
        ContainerStatus.Text = "Saved. Enter the next name and Save, or use the scene toolbar + to draw the saved item.";
        try
        {
            Clipboard.SetText(savedName);
            ContainerStatus.Text += " Saved name copied to clipboard.";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            ContainerStatus.Text += " Clipboard is busy; the item was saved.";
        }
    }

    internal void RepeatNew_Click(object sender, RoutedEventArgs e)
    {
        UpdateRepeatNewButton();
        if (!SceneToolbarNewButton.IsEnabled)
        {
            return;
        }
        if (lastAddWasChild)
        {
            if (selectedId == 0)
            {
                selectedId = lastChildParentId;
            }
            NewGeometry_Click(sender, e);
        }
        else
        {
            New_Click(sender, e);
        }
    }
}
