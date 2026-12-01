using System.Windows;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
using ViewDesignerUserControls.Views;
namespace Catori.Studio.Dev.UserControls.Controllers;
public sealed class BuildingRoofPreviewController
{
    private readonly SceneWorldToolbarUC view;
    private ModelDesignerSharpDXUC? viewer;
    public BuildingRoofPreviewController(SceneWorldToolbarUC view)
    {
        this.view = view;
    }
    public void Bind(ModelDesignerSharpDXUC? value)
    {
        if (viewer is not null)
        {
            viewer.StatusChanged -= Refresh;
        }
        viewer = value;
        if (viewer is not null)
        {
            viewer.StatusChanged += Refresh;
        }
        Refresh();
    }
    private void Refresh(object? sender, EventArgs e)
    {
        Refresh();
    }
    public void Refresh()
    {
        int count = viewer is null ? 0 : BuildingRoofVisibility.Apply(viewer, view.SceneShowRoofsCheckBox.IsChecked == true);
        view.SceneShowRoofsCheckBox.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
}
