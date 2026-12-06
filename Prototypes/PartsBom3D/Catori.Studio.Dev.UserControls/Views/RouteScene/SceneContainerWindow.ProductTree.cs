using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.UserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class SceneContainerWindow
{
    private void ContainerTreeContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        if (ContainerTree.SelectedItem is SceneContainerTreeNode { IsProduct: true })
        {
            e.Handled = true;
        }
    }

    private void SelectReadOnlyProduct(SceneContainerTreeNode product)
    {
        selectedId = 0;
        EditingGeometryId = 0;
        highlight(null);
        containerEditor.Hide();
        childEditor.Hide();
        RefreshDrawingToolbar();
        SceneToolbarSelection.Text = product.Label;
        ContainerStatus.Text = "Assigned product. Edit its shelf, table or rack to manage its contents.";
    }
}

