using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public static class SceneContainerSchema
{
    public static string LocationColumn(SqliteConnection connection, SqliteTransaction? transaction = null)
    {
        using var command = new SqliteCommand("PRAGMA table_info(SceneContainer);", connection, transaction);
        using var reader = command.ExecuteReader();
        bool hasViewJson = false;
        while (reader.Read())
        {
            string name = reader.GetString(1);
            if (name.Equals("LocationJSON", StringComparison.OrdinalIgnoreCase))
            {
                return "LocationJSON";
            }
            hasViewJson |= name.Equals("ViewJSON", StringComparison.OrdinalIgnoreCase);
        }
        return hasViewJson ? "ViewJSON" : throw new InvalidOperationException("SceneContainer needs a LocationJSON or ViewJSON column.");
    }

    public static void Ensure(string connectionString)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT count(*) FROM sqlite_master WHERE type='table' AND name='SceneContainer';";
            if (Convert.ToInt64(check.ExecuteScalar()) > 0)
            {
                EnsureDescription(connection);
                return;
            }
        }
        string source = new SqliteConnectionStringBuilder(connectionString).DataSource;
        if (source != ":memory:")
        {
            using var backup = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = source + ".before-scene-containers-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".db" }.ToString());
            backup.Open();
            connection.BackupDatabase(backup);
        }
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "CREATE TABLE SceneContainer(SceneContainerId INTEGER PRIMARY KEY AUTOINCREMENT, SceneId INTEGER NOT NULL REFERENCES ViewScene(LayoutSceneId) ON DELETE CASCADE, Name TEXT NOT NULL, Description TEXT NOT NULL DEFAULT '', LocationJSON TEXT NOT NULL CHECK(json_valid(LocationJSON)), UNIQUE(SceneId,Name));");
        foreach (string table in new[] { "SceneGeometry", "SceneControl" })
        {
            Execute(connection, transaction, $"ALTER TABLE {table} ADD COLUMN SceneContainerId INTEGER REFERENCES SceneContainer(SceneContainerId) ON DELETE SET NULL;");
            string sceneColumn = table == "SceneGeometry" ? "LayoutSceneId" : "SceneId";
            foreach (string operation in new[] { "INSERT", "UPDATE" })
            {
                Execute(connection, transaction, $"CREATE TRIGGER {table}_Container_{operation} BEFORE {operation} ON {table} WHEN NEW.SceneContainerId IS NOT NULL AND NOT EXISTS(SELECT 1 FROM SceneContainer WHERE SceneContainerId=NEW.SceneContainerId AND SceneId=NEW.{sceneColumn}) BEGIN SELECT RAISE(ABORT,'Container and child must belong to the same scene'); END;");
            }
        }
        Execute(connection, transaction, "CREATE TRIGGER SceneContainer_NoSceneChange BEFORE UPDATE OF SceneId ON SceneContainer WHEN NEW.SceneId<>OLD.SceneId BEGIN SELECT RAISE(ABORT,'A container cannot change scenes'); END;");
        Execute(connection, transaction, """
            CREATE TRIGGER SceneContainer_PreserveChildren BEFORE DELETE ON SceneContainer BEGIN
                UPDATE ViewPoint SET X=X+coalesce(json_extract(OLD.LocationJSON,'$.X'),0),Y=Y+coalesce(json_extract(OLD.LocationJSON,'$.Y'),0)
                    WHERE SceneGeometryId IN (SELECT SceneGeometryId FROM SceneGeometry WHERE SceneContainerId=OLD.SceneContainerId);
                UPDATE SceneGeometry SET X=X+coalesce(json_extract(OLD.LocationJSON,'$.X'),0),Y=Y+coalesce(json_extract(OLD.LocationJSON,'$.Y'),0)
                    WHERE SceneContainerId=OLD.SceneContainerId;
                UPDATE SceneControl SET Left=Left+coalesce(json_extract(OLD.LocationJSON,'$.X'),0),Top=Top+coalesce(json_extract(OLD.LocationJSON,'$.Y'),0)
                    WHERE SceneContainerId=OLD.SceneContainerId;
            END;
            """);
        var columns = new List<string>();
        using (var command = new SqliteCommand("PRAGMA table_info(SceneGeometry);", connection, transaction))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }
        }
        string geometry = string.Join(",", columns.Select(column => "\"" + column + "\""));
        string controls = string.Join(",", columns.Select(column => column switch
        {
            "SceneGeometryId" => "SceneControlId AS SceneGeometryId",
            "LayoutSceneId" => "SceneId AS LayoutSceneId",
            "ItemName" => "ControlName AS ItemName",
            "X" => "Left AS X",
            "Y" => "Top AS Y",
            _ => "\"" + column + "\"",
        }));
        Execute(connection, transaction, "DROP VIEW SceneItemView;");
        Execute(connection, transaction, $"CREATE VIEW SceneItemView AS SELECT {geometry} FROM SceneGeometry UNION ALL SELECT {controls} FROM SceneControl;");
        transaction.Commit();
    }

    private static void EnsureDescription(SqliteConnection connection)
    {
        using var check = new SqliteCommand("SELECT count(*) FROM pragma_table_info('SceneContainer') WHERE lower(name)='description';", connection);
        if (Convert.ToInt64(check.ExecuteScalar()) == 0)
        {
            using var add = new SqliteCommand("ALTER TABLE SceneContainer ADD COLUMN Description TEXT NOT NULL DEFAULT '';", connection);
            add.ExecuteNonQuery();
        }
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = new SqliteCommand(sql, connection, transaction);
        command.ExecuteNonQuery();
    }
}

