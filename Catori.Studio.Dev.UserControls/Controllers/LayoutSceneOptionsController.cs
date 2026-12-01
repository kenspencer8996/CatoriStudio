using System.Windows;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.ViewModels;
using Catori.Studio.Dev.UserControls.Views;
using ViewDesignerTool.Objects.Data;
namespace Catori.Studio.Dev.UserControls.Controllers;
public sealed class LayoutSceneOptionsController
{
    public LayoutSceneOptionsController(ViewSceneEditView view, ViewSceneViewModel scene)
    {
        var parent = new ViewRepository().Get(scene.ViewId)
            ?? throw new InvalidOperationException("Open a saved view before editing its layout scenes.");
        view.SceneLibraryControlComboBox.ItemsSource = SceneLibraryControlCatalog.GetControls(scene.UserControlXamlPath, parent.WorldType);
        view.SceneBuildingBuilderButton.Visibility = parent.WorldType == ViewWorldType.ThreeDimensional ? Visibility.Visible : Visibility.Collapsed;
    }
}
