using Microsoft.Data.Sqlite;
using Catori.Studio.Dev.Data;
namespace ViewDesignerTool.Objects.Data;

public static class SceneGeometrySchema
{
    public static void Ensure()
    {
        LayoutItemForeignKeyRepair.Repair();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = SqlHelper.GetDatabasePath(),
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = true
        }.ToString());
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var tables = new List<string>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                tables.Add(reader.GetString(0));
            }
        }
        if (tables.Contains("ViewLayoutItem"))
        {
            if (tables.Contains("SceneGeometry"))
            {
                throw new InvalidOperationException("Both geometry tables exist; resolve them before migrating.");
            }
            Execute(connection, transaction, "ALTER TABLE ViewLayoutItem RENAME TO SceneGeometry;");
            tables.Remove("ViewLayoutItem");
            tables.Add("SceneGeometry");
        }
        foreach (string table in tables)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT count(*) FROM pragma_table_info($table) WHERE name = 'ViewLayoutItemId';";
            command.Parameters.AddWithValue("$table", table);
            if (Convert.ToInt64(command.ExecuteScalar()) != 0)
            {
                Execute(connection, transaction, $"ALTER TABLE {Quote(table)} RENAME COLUMN ViewLayoutItemId TO SceneGeometryId;");
            }
        }
        foreach (string table in new[] { "ViewScenePath", "LayoutScentPath" })
        {
            if (!tables.Contains(table))
            {
                continue;
            }
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"SELECT count(*) FROM {Quote(table)};";
            if (Convert.ToInt64(command.ExecuteScalar()) != 0)
            {
                throw new InvalidOperationException($"{table} contains paths. Move them into SceneGeometry before retiring the table.");
            }
            Execute(connection, transaction, $"DROP TABLE {Quote(table)};");
        }
        transaction.Commit();
    }

    private static string Quote(string identifier)
    {
        return "\"" + identifier.Replace("\"", "\"\"") + "\"";
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
