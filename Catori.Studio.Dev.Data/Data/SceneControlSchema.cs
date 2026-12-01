using Microsoft.Data.Sqlite;
using System.Text.RegularExpressions;

namespace ViewDesignerTool.Objects.Data;

/// <summary>Separates placed controls from authored geometry without changing existing item IDs.</summary>
public static class SceneControlSchema
{
    public const string GeometryTypes = "'path','line','pline','polyline','poly','polygon','rectangle','ellipse','zone'";
    public static bool IsGeometry(string itemType)
    {
        return new[] { "Path", "Line", "PLine", "Polyline", "Poly", "Polygon", "Rectangle", "Ellipse", "Zone" }
            .Contains(itemType.Trim(), StringComparer.OrdinalIgnoreCase);
    }

    public static void Require(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        };
        using var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        using var command = new SqliteCommand("SELECT count(*) FROM sqlite_master WHERE name='SceneItemView' AND type='view';", connection);
        if (Convert.ToInt64(command.ExecuteScalar()) == 0)
        {
            throw new InvalidOperationException("The SceneControl database migration must be applied before opening the view designer. The live database is not migrated automatically.");
        }
    }

    public static void Ensure(string connectionString)
    {
        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            ForeignKeys = false,
            Pooling = false,
            Mode = SqliteOpenMode.ReadWrite
        };
        using var connection = new SqliteConnection(builder.ToString());
        connection.Open();
        using (var check = new SqliteCommand("SELECT count(*) FROM sqlite_master WHERE name='SceneItemView' AND type='view';", connection))
        {
            if (Convert.ToInt64(check.ExecuteScalar()) != 0)
            {
                return;
            }
        }
        string backupPath = builder.DataSource + ".before-scene-control-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".db";
        using (var backup = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = backupPath,
            Pooling = false
        }.ToString()))
        {
            backup.Open();
            connection.BackupDatabase(backup);
        }
        using var transaction = connection.BeginTransaction();
        var existingViolations = ForeignKeyViolations(connection, transaction);
        if (Scalar(connection, transaction, "SELECT count(*) FROM sqlite_master WHERE name='SceneControl' AND type='table';") != 0)
        {
            if (Scalar(connection, transaction, "SELECT count(*) FROM SceneControl;") != 0)
            {
                throw new InvalidOperationException("The legacy SceneControl table already contains controls. Merge those records before splitting geometry.");
            }
            Execute(connection, transaction, "DROP TABLE SceneControl;");
        }
        string definition;
        using (var command = new SqliteCommand("SELECT sql FROM sqlite_master WHERE name='SceneGeometry' AND type='table';", connection, transaction))
        {
            definition = (string?)command.ExecuteScalar() ?? throw new InvalidOperationException("SceneGeometry must exist before splitting controls.");
        }
        string controlFilter = $"lower(trim(ItemType)) NOT IN ({GeometryTypes})";
        if (Scalar(connection, transaction, $"SELECT count(*) FROM ViewPoint WHERE SceneGeometryId IN (SELECT SceneGeometryId FROM SceneGeometry WHERE {controlFilter});") != 0)
        {
            throw new InvalidOperationException("A control contains geometry points. Resolve those points before migrating controls.");
        }
        Execute(connection, transaction, """
            CREATE TABLE SceneItem (
                SceneItemId INTEGER PRIMARY KEY AUTOINCREMENT,
                ItemKind TEXT NOT NULL CHECK(ItemKind IN ('Control','Geometry'))
            );
            """);
        Execute(connection, transaction, $"INSERT INTO SceneItem(SceneItemId,ItemKind) SELECT SceneGeometryId,CASE WHEN {controlFilter} THEN 'Control' ELSE 'Geometry' END FROM SceneGeometry;");
        Execute(connection, transaction, "UPDATE sqlite_sequence SET seq=max(seq,coalesce((SELECT seq FROM sqlite_sequence WHERE name='SceneGeometry'),0)) WHERE name='SceneItem';");
        string controlDefinition = definition[definition.IndexOf('(')..].Replace("SceneGeometryId", "SceneControlId")
            .Replace("LayoutSceneId", "SceneId").Replace("REFERENCES ViewScene(SceneId)", "REFERENCES ViewScene(LayoutSceneId)")
            .Replace("ItemName", "ControlName");
        controlDefinition = Regex.Replace(controlDefinition, @"\bX\b", "Left");
        controlDefinition = Regex.Replace(controlDefinition, @"\bY\b", "Top");
        Execute(connection, transaction, $"CREATE TABLE SceneControl {controlDefinition}");
        Execute(connection, transaction, $"INSERT INTO SceneControl SELECT * FROM SceneGeometry WHERE {controlFilter};");
        Execute(connection, transaction, "ALTER TABLE SceneControl ADD COLUMN ControlType TEXT;");
        RebuildReferences(connection, transaction);
        Execute(connection, transaction, $"DELETE FROM SceneGeometry WHERE {controlFilter};");
        var columns = new List<string>();
        using (var command = new SqliteCommand("PRAGMA table_info(SceneGeometry);", connection, transaction))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }
        }
        string geometryProjection = string.Join(",", columns.Select(Quote));
        string controlProjection = string.Join(",", columns.Select(column => column switch
        {
            "SceneGeometryId" => "SceneControlId AS SceneGeometryId",
            "LayoutSceneId" => "SceneId AS LayoutSceneId",
            "ItemName" => "ControlName AS ItemName",
            "X" => "Left AS X",
            "Y" => "Top AS Y",
            _ => Quote(column)
        }));
        // The shared designer projection retains the legacy ID alias for existing view models.
        Execute(connection, transaction, $"CREATE VIEW SceneItemView AS SELECT {geometryProjection} FROM SceneGeometry UNION ALL SELECT {controlProjection} FROM SceneControl;");
        foreach (var table in new[] { "SceneControl", "SceneGeometry" })
        {
            bool control = table == "SceneControl";
            string id = control ? "SceneControlId" : "SceneGeometryId";
            string kind = control ? "Control" : "Geometry";
            string otherTable = control ? "SceneGeometry" : "SceneControl";
            string otherId = control ? "SceneGeometryId" : "SceneControlId";
            string invalidType = control ? $"lower(trim(NEW.ItemType)) IN ({GeometryTypes})" : $"lower(trim(NEW.ItemType)) NOT IN ({GeometryTypes})";
            foreach (string operation in new[] { "INSERT", "UPDATE" })
            {
                Execute(connection, transaction, $"""
                    CREATE TRIGGER {table}_Validate_{operation} BEFORE {operation} ON {table}
                    BEGIN
                        SELECT CASE WHEN {invalidType} THEN RAISE(ABORT,'Item belongs in the other scene table') END;
                        SELECT CASE WHEN NOT EXISTS(SELECT 1 FROM SceneItem WHERE SceneItemId=NEW.{id} AND ItemKind='{kind}')
                            THEN RAISE(ABORT,'Scene item identity must be allocated before saving') END;
                    END;
                    """);
            }
            Execute(connection, transaction, $"""
                CREATE TRIGGER {table}_DeleteIdentity AFTER DELETE ON {table}
                BEGIN
                    DELETE FROM SceneItem WHERE SceneItemId=OLD.{id}
                        AND NOT EXISTS(SELECT 1 FROM {otherTable} WHERE {otherId}=OLD.{id});
                END;
                """);
        }
        Execute(connection, transaction, """
            CREATE TRIGGER SceneItem_DeleteContents AFTER DELETE ON SceneItem
            BEGIN
                DELETE FROM SceneControl WHERE SceneControlId=OLD.SceneItemId;
                DELETE FROM SceneGeometry WHERE SceneGeometryId=OLD.SceneItemId;
            END;
            CREATE INDEX IX_SceneControl_Scene ON SceneControl(SceneId);
            """);
        if (ForeignKeyViolations(connection, transaction).Except(existingViolations).Any())
        {
            throw new InvalidOperationException("The control split introduced a foreign-key violation and was rolled back.");
        }
        transaction.Commit();
    }

    private static HashSet<string> ForeignKeyViolations(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = new SqliteCommand("PRAGMA foreign_key_check;", connection, transaction);
        using var reader = command.ExecuteReader();
        var result = new HashSet<string>();
        while (reader.Read())
        {
            result.Add(reader.GetString(0) + ":" + reader.GetInt64(1) + ":" + reader.GetInt64(3));
        }
        return result;
    }

    private static void RebuildReferences(SqliteConnection connection, SqliteTransaction transaction)
    {
        var tables = new List<(string Name, string Sql)>();
        using (var command = new SqliteCommand("SELECT name,sql FROM sqlite_master WHERE type='table' AND sql LIKE '%REFERENCES%SceneGeometry%';", connection, transaction))
        using (var reader = command.ExecuteReader())
        {
            while (reader.Read())
            {
                if (reader.GetString(0) != "ViewPoint")
                {
                    tables.Add((reader.GetString(0), reader.GetString(1)));
                }
            }
        }
        foreach (var table in tables)
        {
            string definition = Regex.Replace(table.Sql[table.Sql.IndexOf('(')..],
                "(?i)REFERENCES\\s+[\\\"\\[`]?SceneGeometry[\\\"\\]`]?\\s*\\(\\s*[\\\"\\[`]?SceneGeometryId[\\\"\\]`]?\\s*\\)",
                "REFERENCES SceneItem(SceneItemId)");
            var objects = new List<string>();
            using (var command = new SqliteCommand("SELECT sql FROM sqlite_master WHERE tbl_name=@table AND type IN ('index','trigger') AND sql IS NOT NULL;", connection, transaction))
            {
                command.Parameters.AddWithValue("@table", table.Name);
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    objects.Add(reader.GetString(0));
                }
            }
            using var sequenceCommand = new SqliteCommand("SELECT coalesce(max(seq),0) FROM sqlite_sequence WHERE name=@Table;", connection, transaction);
            sequenceCommand.Parameters.AddWithValue("@Table", table.Name);
            long sequence = Convert.ToInt64(sequenceCommand.ExecuteScalar());
            string temporary = "__ControlSplit_" + table.Name;
            Execute(connection, transaction, $"CREATE TABLE {Quote(temporary)} {definition}");
            Execute(connection, transaction, $"INSERT INTO {Quote(temporary)} SELECT * FROM {Quote(table.Name)};");
            Execute(connection, transaction, $"DROP TABLE {Quote(table.Name)};");
            Execute(connection, transaction, $"ALTER TABLE {Quote(temporary)} RENAME TO {Quote(table.Name)};");
            foreach (string sql in objects)
            {
                Execute(connection, transaction, sql);
            }
            using var preserveSequence = new SqliteCommand("UPDATE sqlite_sequence SET seq=max(seq,@Sequence) WHERE name=@Table;", connection, transaction);
            preserveSequence.Parameters.AddWithValue("@Sequence", sequence);
            preserveSequence.Parameters.AddWithValue("@Table", table.Name);
            preserveSequence.ExecuteNonQuery();
        }
    }

    private static long Scalar(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = new SqliteCommand(sql, connection, transaction);
        return Convert.ToInt64(command.ExecuteScalar());
    }
    private static string Quote(string name)
    {
        return "\"" + name.Replace("\"", "\"\"") + "\"";
    }
    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = new SqliteCommand(sql, connection, transaction);
        command.ExecuteNonQuery();
    }
}
