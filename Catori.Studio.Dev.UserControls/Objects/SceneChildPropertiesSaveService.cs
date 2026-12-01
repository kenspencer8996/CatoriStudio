using System.Text.RegularExpressions;
using Catori.Studio.Dev.Data.Repositories;
using Microsoft.Data.Sqlite;
using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed class SceneChildPropertiesSaveService
{
    private readonly SceneGeometryRepository repository;

    public SceneChildPropertiesSaveService(SceneGeometryRepository repository)
    {
        this.repository = repository;
    }

    public long Save(long locationId, long sceneId, SceneGeometryEntity edited)
    {
        if (!Regex.IsMatch(edited.ItemName, "^[A-Za-z_][A-Za-z0-9_]*$") || !double.IsFinite(edited.RotationDegrees))
        {
            throw new ArgumentException("Enter a valid child name and a finite rotation angle.");
        }
        var scene = repository.GetSceneGeometrys(locationId, sceneId);
        if (scene.Any(item => item.SceneGeometryId != edited.SceneGeometryId && item.ItemName == edited.ItemName))
        {
            throw new ArgumentException($"A geometry item named '{edited.ItemName}' already exists in this scene.");
        }
        var item = edited.SceneGeometryId == 0 ? new SceneGeometryEntity
        {
            ViewId = locationId,
            LayoutSceneId = sceneId,
            SceneContainerId = edited.SceneContainerId,
            IsVisible = true,
            Color = "Transparent"
        } : scene.Single(candidate => candidate.SceneGeometryId == edited.SceneGeometryId);
        if (edited.SceneGeometryId == 0)
        {
            var parent = new SceneContainerRepository(repository.DatabasePath).GetByScene(sceneId).Single(container => container.SceneContainerId == edited.SceneContainerId);
            item.X = parent.X;
            item.Y = parent.Y;
            scene.Add(item);
        }
        // Rotate using the existing group behavior before changing the destination's major type.
        if (Math.Abs(item.RotationDegrees - edited.RotationDegrees) > .0000001)
        {
            ChildShelfRotation.Apply(item, scene, edited.RotationDegrees);
        }
        item.ItemName = edited.ItemName;
        item.Notes = edited.Notes;
        item.MajorItemType = edited.MajorItemType;
        item.ItemType = edited.ItemType;
        var connection = new SqliteConnectionStringBuilder { DataSource = repository.DatabasePath }.ToString();
        new SceneGeometrySaveService(connection).SaveScene(locationId, sceneId, scene);
        return item.SceneGeometryId;
    }
}

