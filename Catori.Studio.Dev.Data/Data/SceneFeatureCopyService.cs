using System.Text.Json;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.Data.Repositories;
using Microsoft.Data.Sqlite;
using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.Data.Data;

public sealed class SceneFeatureCopyService
{
    private readonly string databasePath;

    public SceneFeatureCopyService(string databasePath)
    {
        this.databasePath = databasePath;
    }

    public long Copy(long locationId, long sceneId, long containerId, long childId)
    {
        var repository = new SceneGeometryRepository(databasePath);
        var scene = repository.GetSceneGeometrys(locationId, sceneId);
        var containers = new SceneContainerRepository(databasePath).GetByScene(sceneId);
        var sourceContainer = childId == 0 ? containers.Single(item => item.SceneContainerId == containerId) : null;
        var source = childId == 0 ? scene.Where(item => item.SceneContainerId == containerId).ToList()
            : new List<SceneGeometryEntity> { scene.Single(item => item.SceneGeometryId == childId) };
        var ids = source.Select(item => item.SceneGeometryId).ToHashSet();
        for (int index = 0; index < source.Count; index++)
        {
            var item = source[index];
            if (item.MajorItemType is not ("Shelf" or "Table" or "Rack") || string.IsNullOrWhiteSpace(item.ItemDataJson))
            {
                continue;
            }
            var contents = JsonSerializer.Deserialize<PlaceableItemCollection>(item.ItemDataJson);
            foreach (long id in contents?.GeneratedSceneItemIds ?? [])
            {
                if (ids.Add(id))
                {
                    source.Add(scene.Single(candidate => candidate.SceneGeometryId == id));
                }
            }
        }
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true }.ToString());
        connection.Open();
        using var transaction = connection.BeginTransaction();
        long parentId = containerId;
        if (sourceContainer != null)
        {
            string name = UniqueName(sourceContainer.Name, containers.Select(item => item.Name).ToHashSet());
            string column = SceneContainerSchema.LocationColumn(connection, transaction);
            using var insert = new SqliteCommand($"INSERT INTO SceneContainer(SceneId,Name,Description,{column}) VALUES(@Scene,@Name,@Description,@Location); SELECT last_insert_rowid();", connection, transaction);
            insert.Parameters.AddWithValue("@Scene", sceneId);
            insert.Parameters.AddWithValue("@Name", name);
            insert.Parameters.AddWithValue("@Description", sourceContainer.Description);
            insert.Parameters.AddWithValue("@Location", sourceContainer.LocationJSON);
            parentId = Convert.ToInt64(insert.ExecuteScalar());
        }
        using var schema = new SqliteCommand("SELECT count(*) FROM pragma_table_info('SceneGeometry') WHERE name='ViewId';", connection, transaction);
        bool legacy = Convert.ToInt64(schema.ExecuteScalar()) != 0;
        var names = scene.Select(item => item.ItemName).ToHashSet();
        var copies = new Dictionary<long, SceneGeometryEntity>();
        foreach (var item in source)
        {
            var copy = JsonSerializer.Deserialize<SceneGeometryEntity>(JsonSerializer.Serialize(item))!;
            copy.SceneGeometryId = 0;
            copy.SceneContainerId = sourceContainer != null ? parentId : item.SceneContainerId;
            copy.ItemName = UniqueName(item.ItemName, names);
            copy.CreatedAt = null;
            copy.UpdatedAt = null;
            copy.SceneGeometryId = SceneGeometryWriter.InsertSceneGeometry(connection, transaction, copy, legacy);
            for (int index = 0; index < copy.CurrentPoints.Count; index++)
            {
                var point = copy.CurrentPoints[index];
                point.SceneGeometryId = copy.SceneGeometryId;
                point.ViewId = locationId;
                point.PointIndex = index;
                point.ViewLayoutPointId = SceneGeometryWriter.InsertViewPoint(connection, transaction, point);
            }
            copies.Add(item.SceneGeometryId, copy);
        }
        foreach (var copy in copies.Values.Where(item => item.MajorItemType is "Shelf" or "Table" or "Rack" && !string.IsNullOrWhiteSpace(item.ItemDataJson)))
        {
            var contents = JsonSerializer.Deserialize<PlaceableItemCollection>(copy.ItemDataJson!)!;
            contents.DestinationId = copy.SceneGeometryId;
            foreach (var placement in contents.Items)
            {
                placement.DestinationId = checked((int)copy.SceneGeometryId);
            }
            contents.GeneratedSceneItemIds = contents.GeneratedSceneItemIds.Select(id => copies[id].SceneGeometryId).ToList();
            copy.ItemDataJson = JsonSerializer.Serialize(contents);
            SceneGeometryWriter.UpdateSceneGeometry(connection, transaction, copy, legacy);
        }
        transaction.Commit();
        return sourceContainer != null ? parentId : copies[childId].SceneGeometryId;
    }

    private static string UniqueName(string source, HashSet<string> names)
    {
        string candidate = source + "_Copy";
        int suffix = 2;
        while (!names.Add(candidate))
        {
            candidate = source + "_Copy" + suffix++;
        }
        return candidate;
    }
}
