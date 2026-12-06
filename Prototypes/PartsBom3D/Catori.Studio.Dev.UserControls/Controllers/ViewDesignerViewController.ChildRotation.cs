using Catori.Studio.Dev.UserControls.Objects;
using Microsoft.Data.Sqlite;
using ViewDesignerTool.Objects.Data;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private void RotateContainerChild(long id, double angle)
    {
        if (_activeScene == null || !SaveBeforeSceneChange())
        {
            throw new InvalidOperationException("Save the current scene before rotating a child.");
        }
        var scene = viewDesignerRepository.GetSceneGeometrys(_locationId, _activeScene.LayoutSceneId);
        var child = scene.Single(item => item.SceneGeometryId == id);
        ChildShelfRotation.Apply(child, scene, angle);
        var connection = new SqliteConnectionStringBuilder { DataSource = viewDesignerRepository.DatabasePath }.ToString();
        new SceneGeometrySaveService(connection).SaveScene(_locationId, _activeScene.LayoutSceneId, scene);
        LoadSceneGeometry(_locationId);
    }
}
