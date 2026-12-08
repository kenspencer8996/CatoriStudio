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
        if (scene.LayoutSceneId == 0 && parent.WorldType == ViewWorldType.ThreeDimensional && string.IsNullOrWhiteSpace(scene.Scene3DJson))
        {
            scene.Scene3DJson = ModelDesignerSharpDX.Services.WorldSceneState.Empty;
        }
        if (!string.IsNullOrWhiteSpace(scene.UserControlXamlPath))
        {
            scene.UserControlXamlPath = SceneUserControlSource.ResolvePath(scene.UserControlXamlPath);
        }
        view.SceneLibraryControlComboBox.ItemsSource = SceneLibraryControlCatalog.GetControls(scene.UserControlXamlPath, parent.WorldType);
        view.SceneBuildingBuilderButton.Visibility = parent.WorldType == ViewWorldType.ThreeDimensional ? Visibility.Visible : Visibility.Collapsed;
    }
}
