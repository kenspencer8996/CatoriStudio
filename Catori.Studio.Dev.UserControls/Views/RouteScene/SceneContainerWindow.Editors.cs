using System.Windows;
using System.Windows.Controls;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private SceneContainerEditWindow containerEditor = null!;
    private SceneChildEditWindow childEditor = null!;
    private bool closingEditors;

    private TextBox ContainerDescriptionInput => containerEditor.ContainerDescriptionInput;
    private TextBox ContainerNameInput => containerEditor.ContainerNameInput;
    private TextBox ContainerXInput => containerEditor.ContainerXInput;
    private TextBox ContainerYInput => containerEditor.ContainerYInput;
    private TextBox ContainerWidthInput => containerEditor.ContainerWidthInput;
    private TextBox ContainerHeightInput => containerEditor.ContainerHeightInput;
    private TextBox ContainerRotationInput => containerEditor.ContainerRotationInput;
    private Button SaveSceneContainerButton => containerEditor.SaveSceneContainerButton;
    private Button DeleteContainerKeepChildrenButton => containerEditor.DeleteContainerKeepChildrenButton;
    private Button DeleteContainerChildrenButton => containerEditor.DeleteContainerChildrenButton;
    private TextBox ContainerChildNameInput => childEditor.ContainerChildNameInput;
    private ComboBox ContainerChildTypeSelector => childEditor.ContainerChildTypeSelector;
    private ComboBox ContainerChildItemTypeSelector => childEditor.ContainerChildItemTypeSelector;
    private TextBox ChildRotationInput => childEditor.ChildRotationInput;
    private Button SaveChildRotationButton => childEditor.SaveChildRotationButton;
    private ComboBox ContainerExistingItemSelector => childEditor.ContainerExistingItemSelector;
    private ComboBox ContainerAttachItemSelector => childEditor.ContainerAttachItemSelector;
    private Button AttachContainerChildButton => childEditor.AttachContainerChildButton;
    private Button DetachContainerChildButton => childEditor.DetachContainerChildButton;

    private void InitializeEditors()
    {
        containerEditor = new SceneContainerEditWindow(this) { DataContext = ContainerStatus };
        childEditor = new SceneChildEditWindow(this) { DataContext = ContainerStatus };
        containerEditor.IsVisibleChanged += (_, _) => UpdateRepeatNewButton();
        childEditor.IsVisibleChanged += (_, _) => UpdateRepeatNewButton();
        Loaded += (_, _) =>
        {
            containerEditor.Owner = this;
            childEditor.Owner = this;
        };
        containerEditor.Closing += (_, e) =>
        {
            e.Cancel = !closingEditors;
            if (!closingEditors)
            {
                containerEditor.Hide();
            }
        };
        childEditor.Closing += (_, e) =>
        {
            e.Cancel = !closingEditors;
            if (!closingEditors)
            {
                childEditor.Hide();
            }
        };
        Closing += (_, _) =>
        {
            closingEditors = true;
            containerEditor.Close();
            childEditor.Close();
        };
    }

    private void OpenContainerEditor()
    {
        childEditor.Hide();
        containerEditor.Show();
        containerEditor.Activate();
        ContainerNameInput.Focus();
    }

    private void OpenChildEditor()
    {
        containerEditor.Hide();
        childEditor.Show();
        childEditor.Activate();
        ContainerChildNameInput.Focus();
    }

    private void HideEditorsForDrawing()
    {
        containerEditor.Hide();
        childEditor.Hide();
        Activate();
    }
}


