using Catori.Studio.Dev.Data;
using Microsoft.Data.Sqlite;

namespace ViewDesignerTool.Objects.Data;

/// <summary>
/// Saves a scene's pending geometry and points as one atomic database operation.
/// Existing immediate additions/deletions remain the responsibility of their editors.
/// </summary>
public sealed class SceneGeometrySaveService
{
    private readonly string _connectionString;

    public SceneGeometrySaveService()
        : this(SqlHelper.GetConnectionString())
    {
    }

    public SceneGeometrySaveService(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            ForeignKeys = true,
            Mode = SqliteOpenMode.ReadWrite
        };
        _connectionString = builder.ToString();
        SceneControlSchema.Require(_connectionString);
        Catori.Studio.Dev.Data.Data.SceneContainerSchema.Ensure(_connectionString);
    }

    public void SaveScene(long locationId, long sceneId, IReadOnlyList<SceneGeometryEntity> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (locationId <= 0 || sceneId <= 0)
        {
            throw new InvalidOperationException("Select a valid location and scene before saving.");
        }
        ValidateItems(locationId, sceneId, items);
        using var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        ValidateScene(connection, transaction, locationId, sceneId);
        using var schema = new SqliteCommand(
            "SELECT count(*) FROM pragma_table_info('SceneGeometry') WHERE name = 'ViewId';", connection, transaction);
        bool hasLegacyViewId = Convert.ToInt64(schema.ExecuteScalar()) != 0;
        var saved = new List<(SceneGeometryEntity Item, long Id, List<SceneLayoutPointEntity> Points)>();
        foreach (var item in items)
        {
            long id = item.SceneGeometryId;
            if (id == 0)
            {
                id = SceneGeometryWriter.InsertSceneGeometry(connection, transaction, item, hasLegacyViewId);
            }
            else
            {
                ValidateStoredItem(connection, transaction, item, sceneId);
                if (!SceneGeometryWriter.UpdateSceneGeometry(connection, transaction, item, hasLegacyViewId))
                {
                    throw new InvalidOperationException($"The layout item '{item.ItemName}' could not be updated.");
                }
            }
            if (!SceneControlSchema.IsGeometry(item.ItemType))
            {
                saved.Add((item, id, new List<SceneLayoutPointEntity>()));
                continue;
            }
            using var delete = new SqliteCommand(
                "DELETE FROM ViewPoint WHERE SceneGeometryId = @Id;", connection, transaction);
            delete.Parameters.AddWithValue("@Id", id);
            delete.ExecuteNonQuery();
            var points = new List<SceneLayoutPointEntity>();
            for (int index = 0; index < item.CurrentPoints.Count; index++)
            {
                var point = CopyPoint(item.CurrentPoints[index], id, locationId, index);
                point.ViewLayoutPointId = SceneGeometryWriter.InsertViewPoint(connection, transaction, point);
                points.Add(point);
            }
            saved.Add((item, id, points));
        }
        transaction.Commit();
        // Publish generated IDs only after commit. Failed saves can be retried safely.
        foreach (var result in saved)
        {
            result.Item.SceneGeometryId = result.Id;
            result.Item.CurrentPoints = result.Points;
        }
    }

    private static void ValidateScene(SqliteConnection connection, SqliteTransaction transaction, long locationId, long sceneId)
    {
        using var command = new SqliteCommand(
            "SELECT LayoutItemId FROM ViewScene WHERE LayoutSceneId = @Scene;", connection, transaction);
        command.Parameters.AddWithValue("@Scene", sceneId);
        var storedView = command.ExecuteScalar();
        if (storedView is null or DBNull || Convert.ToInt64(storedView) != locationId)
        {
            throw new InvalidOperationException("The selected scene no longer belongs to this location. Reopen the scene before saving.");
        }
    }

    private static void ValidateStoredItem(SqliteConnection connection, SqliteTransaction transaction, SceneGeometryEntity item, long sceneId)
    {
        using var command = new SqliteCommand(
            "SELECT LayoutSceneId FROM SceneItemView WHERE SceneGeometryId = @Id;", connection, transaction);
        command.Parameters.AddWithValue("@Id", item.SceneGeometryId);
        var storedScene = command.ExecuteScalar();
        if (storedScene is null or DBNull || Convert.ToInt64(storedScene) != sceneId)
        {
            throw new InvalidOperationException($"The layout item '{item.ItemName}' was deleted or moved to another scene. Reopen the scene before saving.");
        }
    }

    private static void ValidateItems(long locationId, long sceneId, IReadOnlyList<SceneGeometryEntity> items)
    {
        var ids = new HashSet<long>();
        foreach (var item in items)
        {
            if (item is null || item.ViewId != locationId || item.LayoutSceneId != sceneId)
            {
                throw new InvalidOperationException("Every layout item must belong to the selected scene and location.");
            }
            if (item.SceneGeometryId < 0 || (item.SceneGeometryId > 0 && !ids.Add(item.SceneGeometryId)))
            {
                throw new InvalidOperationException("The scene contains an invalid or duplicate layout item ID.");
            }
            if (string.IsNullOrWhiteSpace(item.ItemName) || string.IsNullOrWhiteSpace(item.ItemType))
            {
                throw new InvalidOperationException("Every layout item must have a name and type.");
            }
            if (!double.IsFinite(item.X) || !double.IsFinite(item.Y) || !double.IsFinite(item.Z)
                || !double.IsFinite(item.Width) || !double.IsFinite(item.Height) || !double.IsFinite(item.RotationDegrees)
                || item.Width < 0 || item.Height < 0)
            {
                throw new InvalidOperationException($"The layout item '{item.ItemName}' has invalid dimensions or coordinates.");
            }
            if (!SceneControlSchema.IsGeometry(item.ItemType) && item.CurrentPoints.Count != 0)
            {
                throw new InvalidOperationException("Control instances cannot contain geometry points.");
            }
            if (item.CurrentPoints is null || item.CurrentPoints.Any(point => point is null
                || !double.IsFinite(point.X) || !double.IsFinite(point.Y)
                || (point.RotationDegrees.HasValue && !double.IsFinite(point.RotationDegrees.Value))))
            {
                throw new InvalidOperationException($"The layout item '{item.ItemName}' has invalid points.");
            }
        }
    }

    private static SceneLayoutPointEntity CopyPoint(SceneLayoutPointEntity point, long id, long locationId, int index)
    {
        return new SceneLayoutPointEntity
        {
            SceneGeometryId = id,
            ViewId = locationId,
            PointIndex = index,
            PointRole = point.PointRole,
            X = point.X,
            Y = point.Y,
            HorizontalPosition = point.HorizontalPosition,
            VerticalPosition = point.VerticalPosition,
            RotationDegrees = point.RotationDegrees,
            CreatedAt = point.CreatedAt,
            UpdatedAt = point.UpdatedAt,
            Notes = point.Notes,
            Color = point.Color,
            IsVisible = point.IsVisible
        };
    }
}

