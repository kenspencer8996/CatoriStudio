using System.Windows;
using Catori.Studio.Dev.UserControls.Views;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    internal void OpenItemPlacement()
    {
        if (_activeScene == null || !SaveBeforeSceneChange())
        {
            MessageBox.Show(Window.GetWindow(_view), "Select a scene first.", "Item Placement");
            return;
        }
        try
        {
            var window = new ItemPlacementWindow(_view.DesignCanvas, _activeScene.SceneName,
                containers: ContainerRepository.GetByScene(_activeScene.LayoutSceneId),
                shelves: sceneGeometrys.Where(item => item.MajorItemType == "Shelf").ToList(),
                apply: ApplyAndDistributeStoreProducts, sceneId: _activeScene.LayoutSceneId,
                getPlacedItems: () => sceneGeometrys.ToList())
            {
                Owner = Window.GetWindow(_view)
            };
            window.ShowDialog();
        }
        catch (Exception exception)
        {
            CodeGenCommon.LogFailure("Open scene item placement", exception);
            MessageBox.Show(Window.GetWindow(_view), "Unable to open item placement: " + exception.Message,
                "Item Placement", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}



