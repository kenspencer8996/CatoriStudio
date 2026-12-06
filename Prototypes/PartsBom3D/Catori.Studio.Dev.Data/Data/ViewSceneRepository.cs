using Catori.Studio.Dev.Data;
using Catori.Studio.Dev.Data.Entities;
using Microsoft.Data.Sqlite;

namespace ViewDesignerTool.Objects.Data;



public sealed class ViewSceneRepository
{
    private readonly string _connectionString;

    public ViewSceneRepository()
    {
        _connectionString = SqlHelper.GetConnectionString();
        SceneGeometrySchema.Ensure();
        EnsureSchema();
        SceneControlSchema.Require(_connectionString);
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private void EnsureSchema()
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        bool hadScenes = ColumnNames(connection, transaction, "ViewScene").Count != 0;
        Execute(connection, transaction, """
            CREATE TABLE IF NOT EXISTS ViewScene (
                LayoutSceneId INTEGER PRIMARY KEY AUTOINCREMENT,
                LayoutItemId INTEGER NOT NULL REFERENCES View(ViewId) ON DELETE CASCADE,
                ImagePath TEXT NULL,
                Ordinal INTEGER NOT NULL DEFAULT 0,
                SceneName TEXT NULL
            );
            """);
        var columns = ColumnNames(connection, transaction, "ViewScene");
        RenameLegacyColumn(connection, transaction, columns, "ViewId", "LayoutItemId");
        RenameLegacyColumn(connection, transaction, columns, "BackgroundImagePath", "ImagePath");
        RenameLegacyColumn(connection, transaction, columns, "Path", "ImagePath");
        RenameLegacyColumn(connection, transaction, columns, "PathNamr", "SceneName");
        if (!columns.Contains("SceneName"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN SceneName TEXT NULL;");
        }
        if (!columns.Contains("Ordinal"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN Ordinal INTEGER NOT NULL DEFAULT 0;");
        }
        if (!columns.Contains("IsActive"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN IsActive INTEGER NOT NULL DEFAULT 1;");
        }
        if (!columns.Contains("AutoTransition"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN AutoTransition INTEGER NOT NULL DEFAULT 1;");
        }
        if (!ColumnNames(connection, transaction, "SceneGeometry").Contains("LayoutSceneId"))
        {
            Execute(connection, transaction, "ALTER TABLE SceneGeometry ADD COLUMN LayoutSceneId INTEGER NULL REFERENCES ViewScene(LayoutSceneId);");
        }
        // Legacy exports enforced names across a whole location, preventing reuse in other scenes.
        using (var legacyIndex = connection.CreateCommand())
        {
            legacyIndex.Transaction = transaction;
            legacyIndex.CommandText = "SELECT count(*) FROM sqlite_schema WHERE type = 'index' AND tbl_name = 'SceneGeometry' AND name = 'UX_ViewLayoutItem_View_ItemName_ItemType';";
            if (Convert.ToInt64(legacyIndex.ExecuteScalar()) != 0)
            {
                Execute(connection, transaction, """
                    DROP INDEX UX_ViewLayoutItem_View_ItemName_ItemType;
                    CREATE UNIQUE INDEX UX_SceneGeometry_Scene_ItemName_ItemType
                    ON SceneGeometry(LayoutSceneId, ItemName, ItemType)
                    WHERE LayoutSceneId IS NOT NULL;
                    CREATE UNIQUE INDEX UX_SceneGeometry_Unassigned_ItemName_ItemType
                    ON SceneGeometry(ViewId, ItemName, ItemType)
                    WHERE LayoutSceneId IS NULL;
                    """);
            }
        }
        Execute(connection, transaction, """
            DROP TRIGGER IF EXISTS SceneGeometry_Scene_Insert;
            DROP TRIGGER IF EXISTS SceneGeometry_Scene_Update;
            DROP INDEX IF EXISTS IX_SceneGeometry_Scene;
            CREATE INDEX IF NOT EXISTS IX_ViewScene_LayoutItemId ON ViewScene(LayoutItemId, Ordinal);
            CREATE INDEX IF NOT EXISTS IX_SceneGeometry_Scene ON SceneGeometry(LayoutSceneId);
            """);
        if (!hadScenes && ColumnNames(connection, transaction, "SceneGeometry").Contains("ViewId"))
        {
            string image = ColumnNames(connection, transaction, "View").Contains("BackgroundImagePath")
                ? "BackgroundImagePath" : "NULL";
            Execute(connection, transaction, $"INSERT INTO ViewScene(LayoutItemId, ImagePath, Ordinal, SceneName) SELECT ViewId, {image}, 0, 'Main' FROM View;");
            Execute(connection, transaction, "UPDATE SceneGeometry SET LayoutSceneId=(SELECT LayoutSceneId FROM ViewScene WHERE LayoutItemId=SceneGeometry.ViewId) WHERE LayoutSceneId IS NULL;");
        }
        if (!columns.Contains("UserControlXamlPath"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN UserControlXamlPath TEXT NOT NULL DEFAULT '';");
        }
        if (!columns.Contains("SceneModelPath"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN SceneModelPath TEXT NOT NULL DEFAULT '';");
        }
        if (!columns.Contains("SceneModelYUp"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN SceneModelYUp INTEGER NOT NULL DEFAULT 1;");
        }
        if (!columns.Contains("Scene3DJson"))
        {
            Execute(connection, transaction, "ALTER TABLE ViewScene ADD COLUMN Scene3DJson TEXT NOT NULL DEFAULT '';");
        }
        transaction.Commit();
    }

    private static HashSet<string> ColumnNames(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA table_info({table});";
        using var reader = command.ExecuteReader();
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.Read())
        {
            result.Add(reader.GetString(1));
        }
        return result;
    }

    private static void RenameLegacyColumn(SqliteConnection connection, SqliteTransaction transaction,
        HashSet<string> columns, string previous, string current)
    {
        if (!columns.Contains(current) && columns.Contains(previous))
        {
            Execute(connection, transaction, $"ALTER TABLE ViewScene RENAME COLUMN {previous} TO {current};");
            columns.Remove(previous);
            columns.Add(current);
        }
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public List<ViewSceneEntity> GetForView(long locationId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT LayoutSceneId, LayoutItemId, SceneName, ImagePath, COALESCE(Ordinal, 0), IsActive ,AutoTransition, UserControlXamlPath, SceneModelPath, SceneModelYUp, Scene3DJson FROM ViewScene WHERE LayoutItemId = $location ORDER BY COALESCE(Ordinal, 0), LayoutSceneId;";
        command.Parameters.AddWithValue("$location", locationId);
        using var reader = command.ExecuteReader();
        var scenes = new List<ViewSceneEntity>();
        while (reader.Read())
        {
            Int32 autoTransInt = reader.IsDBNull(6) ? 0 : reader.GetInt32(6);
            bool autoTransition;
            if (autoTransInt == 0)
                autoTransition = false;
            else
                autoTransition = true;
            scenes.Add(new ViewSceneEntity
            {
                UserControlXamlPath = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                SceneModelPath = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                SceneModelYUp = reader.IsDBNull(9) || reader.GetInt32(9) != 0,
                Scene3DJson = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
                AutoTransition = autoTransition,
                LayoutSceneId = reader.GetInt64(0),
                ViewId = reader.GetInt64(1),
                SceneName = reader.IsDBNull(2) || string.IsNullOrWhiteSpace(reader.GetString(2))
                    ? SceneDisplayName(reader.GetInt64(0), reader.IsDBNull(3) ? null : reader.GetString(3))
                    : reader.GetString(2),
                Ordinal = reader.GetInt32(4),
                IsActive = reader.GetInt64(5) != 0,
                BackgroundImagePath = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
            });
        }
        return scenes;
    }
    public List<ViewSceneEntity> GetByRouteId(long routeId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();

        command.CommandText =
            """
        SELECT s.LayoutSceneId, s.LayoutItemId, s.SceneName, s.ImagePath, s.Ordinal, s.IsActive,AutoTransition, s.UserControlXamlPath, s.SceneModelPath, s.SceneModelYUp, s.Scene3DJson
        FROM ViewScene s
        INNER JOIN RouteScene rs
            ON rs.LayoutSceneId = s.LayoutSceneId
        WHERE rs.RouteId = @RouteId
        ORDER BY rs.Sequence;
        """;

        command.Parameters.AddWithValue(
            "@RouteId",
            routeId);

        using var reader = command.ExecuteReader();

        var scenes = new List<ViewSceneEntity>();
        while (reader.Read())
        {
            Int32 autoTransInt = reader.IsDBNull(6) ? 0 : reader.GetInt32(6);
            bool autoTransition;
            if (autoTransInt == 0)
                autoTransition = false;
            else
                autoTransition = true;
            scenes.Add(new ViewSceneEntity
            {
                UserControlXamlPath = reader.IsDBNull(7) ? string.Empty : reader.GetString(7),
                SceneModelPath = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),
                SceneModelYUp = reader.IsDBNull(9) || reader.GetInt32(9) != 0,
                Scene3DJson = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
                AutoTransition = autoTransition,
                LayoutSceneId = reader.GetInt64(0),
                ViewId = reader.GetInt64(1),
                SceneName = reader.IsDBNull(2) || string.IsNullOrWhiteSpace(reader.GetString(2))
                    ? SceneDisplayName(reader.GetInt64(0), reader.IsDBNull(3) ? null : reader.GetString(3))
                    : reader.GetString(2),
                Ordinal = reader.IsDBNull(4) ? 0 : reader.GetInt32(4),
                IsActive = reader.IsDBNull(5) ? false : reader.GetInt64(5) != 0,
                BackgroundImagePath = reader.IsDBNull(3) ? string.Empty : reader.GetString(3)
            });
        }

        return scenes;
    }
    

    private static string SceneDisplayName(long id, string? imagePath)
    {
        string name = Path.GetFileNameWithoutExtension(imagePath ?? string.Empty);
        return string.IsNullOrWhiteSpace(name) ? $"Scene {id}" : $"{name} ({id})";
    }

    public ViewSceneEntity Add(ViewSceneEntity entity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entity.SceneName);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        long id = Insert(connection, transaction,entity.ViewId, entity.SceneName, entity.BackgroundImagePath, entity.AutoTransition);
        using var contentCommand = connection.CreateCommand();
        contentCommand.Transaction = transaction;
        contentCommand.CommandText = "UPDATE ViewScene SET UserControlXamlPath=$control, SceneModelPath=$model, SceneModelYUp=$up, Scene3DJson=$json, IsActive=$active WHERE LayoutSceneId=$id;";
        contentCommand.Parameters.AddWithValue("$control", entity.UserControlXamlPath);
        contentCommand.Parameters.AddWithValue("$json", entity.Scene3DJson);
        contentCommand.Parameters.AddWithValue("$model", entity.SceneModelPath);
        contentCommand.Parameters.AddWithValue("$up", entity.SceneModelYUp ? 1 : 0);
        contentCommand.Parameters.AddWithValue("$active", entity.IsActive ? 1 : 0);
        contentCommand.Parameters.AddWithValue("$id", id);
        contentCommand.ExecuteNonQuery();
        transaction.Commit();
        return GetForView(entity.ViewId).Single(scene => scene.LayoutSceneId == id);
    }

    private static long Insert(SqliteConnection connection, SqliteTransaction transaction, long locationId, string name, string imagePath, bool autoTransition)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO ViewScene (LayoutItemId, SceneName, ImagePath, Ordinal, AutoTransition)
            SELECT $location, $name, $image, COALESCE((SELECT MAX(Ordinal) + 1 FROM ViewScene WHERE LayoutItemId = $location), 0), $autoTransition
            WHERE EXISTS (SELECT 1 FROM View WHERE ViewId = $location)
              AND NOT EXISTS (SELECT 1 FROM ViewScene WHERE LayoutItemId = $location AND SceneName = $name COLLATE NOCASE);
            """;
        command.Parameters.AddWithValue("$location", locationId);
        command.Parameters.AddWithValue("$autoTransition", autoTransition ? 1 : 0);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$image", imagePath);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("The location no longer exists or already has a scene with that name.");
        }
        command.CommandText = "SELECT last_insert_rowid();";
        return Convert.ToInt64(command.ExecuteScalar());
    }

    //public void UpdateOrdinal(ViewSceneEntity scene, int ordinal)
    //{
    //    using var connection = Open();
    //    using var command = connection.CreateCommand();
    //    command.CommandText = "UPDATE ViewScene SET Ordinal=$ordinal WHERE LayoutSceneId=$scene AND LayoutItemId=$location;";
    //    command.Parameters.AddWithValue("$ordinal", ordinal);
    //    command.Parameters.AddWithValue("$scene", scene.LayoutSceneId);
    //    command.Parameters.AddWithValue("$location", scene.ViewId);
    //    command.ExecuteNonQuery();
    //    scene.Ordinal = ordinal;
    //}

    public void Save3DDefinition(long sceneId, long viewId, string json)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE ViewScene SET Scene3DJson=$json WHERE LayoutSceneId=$scene AND LayoutItemId=$view;";
        command.Parameters.AddWithValue("$json", json);
        command.Parameters.AddWithValue("$scene", sceneId);
        command.Parameters.AddWithValue("$view", viewId);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("The selected 3D scene no longer exists.");
        }
    }

    public void Update(ViewSceneEntity scene)
    {
        try
        {
            using var connection = Open();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE ViewScene SET IsActive=$active, SceneName=$name, ImagePath=$image, UserControlXamlPath=$control, SceneModelPath=$model, SceneModelYUp=$up, Scene3DJson=$json, AutoTransition=$AutoTransition, Ordinal=$ordinal WHERE LayoutSceneId=$scene AND LayoutItemId=$location;";
            command.Parameters.AddWithValue("$control", scene.UserControlXamlPath);
            command.Parameters.AddWithValue("$json", scene.Scene3DJson);
            command.Parameters.AddWithValue("$model", scene.SceneModelPath);
            command.Parameters.AddWithValue("$up", scene.SceneModelYUp ? 1 : 0);
            command.Parameters.AddWithValue("$active", scene.IsActive ? 1 : 0);
            command.Parameters.AddWithValue("$scene", scene.LayoutSceneId);
            command.Parameters.AddWithValue("$location", scene.ViewId);
            command.Parameters.AddWithValue("$name", scene.SceneName);
            command.Parameters.AddWithValue("$image", scene.BackgroundImagePath);
            command.Parameters.AddWithValue("$AutoTransition", scene.AutoTransition);
            command.Parameters.AddWithValue("$ordinal", scene.Ordinal);

            if (command.ExecuteNonQuery() != 1)
            {
                throw new InvalidOperationException("The selected scene no longer exists.");
            }
        }
        catch (Exception ex)
        {
            throw;
        }
    }

    public void Delete(long sceneId, long locationId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.Parameters.AddWithValue("$scene", sceneId);
        command.Parameters.AddWithValue("$location", locationId);
        command.CommandText = "SELECT COUNT(*) FROM ViewScene WHERE LayoutSceneId = $scene AND LayoutItemId = $location;";
        if (Convert.ToInt64(command.ExecuteScalar()) != 1)
        {
            throw new InvalidOperationException("The selected scene no longer exists in this location.");
        }
        command.CommandText = """
            DELETE FROM ViewProductionAssetPart
            WHERE location_layout_item_id IN (SELECT SceneGeometryId FROM SceneItemView WHERE LayoutSceneId = $scene);
            DELETE FROM SceneItem
            WHERE SceneItemId IN (SELECT SceneGeometryId FROM SceneItemView WHERE LayoutSceneId = $scene);
            DELETE FROM ViewScene WHERE LayoutSceneId = $scene AND LayoutItemId = $location;
            """;
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    public void UpdateImage(ViewSceneEntity scene, string imagePath)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE ViewScene SET ImagePath = $image WHERE LayoutSceneId = $scene AND LayoutItemId = $location;";
        command.Parameters.AddWithValue("$image", imagePath);
        command.Parameters.AddWithValue("$scene", scene.LayoutSceneId);
        command.Parameters.AddWithValue("$location", scene.ViewId);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("The selected scene no longer exists.");
        }
        scene.BackgroundImagePath = imagePath;
    }
}



