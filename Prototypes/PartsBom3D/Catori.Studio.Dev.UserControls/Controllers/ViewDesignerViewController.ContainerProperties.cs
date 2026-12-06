using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private long SaveContainerChildProperties(long sceneId, SceneGeometryViewModel edited)
    {
        RequireContainerScene(sceneId);
        if (!SaveBeforeSceneChange())
        {
            throw new InvalidOperationException("Save the current scene before editing child properties.");
        }
        long id = new SceneChildPropertiesSaveService(viewDesignerRepository).Save(_locationId, sceneId, edited.ToEntity());
        LoadSceneGeometry(_locationId);
        _view.LayoutItemsComboBox.SelectedItem = sceneGeometrys.Single(candidate => candidate.SceneGeometryId == id);
        return id;
    }
}
