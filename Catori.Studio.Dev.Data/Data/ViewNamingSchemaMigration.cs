using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data;

public static class ViewNamingSchemaMigration
{
    public static bool NeedsMigration(SqliteConnection connection)
    {
        foreach (string table in GetTables(connection, null))
        {
            if (GetColumns(connection, null, table).Any(column => column.Contains("Location", StringComparison.Ordinal)))
            {
                return true;
            }
        }
        return false;
    }

    public static void Apply(SqliteConnection connection, SqliteTransaction transaction)
    {
        var views = new Dictionary<string, string>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT name, sql FROM sqlite_schema WHERE type = 'view';";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                views.Add(reader.GetString(0), reader.GetString(1));
            }
        }
        foreach (string view in views.Keys)
        {
            Execute(connection, transaction, $"DROP VIEW {Quote(view)};");
        }
        foreach (string table in GetTables(connection, transaction))
        {
            foreach (string column in GetColumns(connection, transaction, table))
            {
                string renamed = column.Replace("Location", "View", StringComparison.Ordinal);
                if (renamed != column)
                {
                    Execute(connection, transaction, $"ALTER TABLE {Quote(table)} RENAME COLUMN {Quote(column)} TO {Quote(renamed)};");
                }
            }
        }
        foreach (string sql in views.Values)
        {
            Execute(connection, transaction, sql.Replace("Location", "View", StringComparison.Ordinal));
        }
        if (GetTables(connection, transaction).Contains("SceneGeometry"))
        {
            Execute(connection, transaction, "UPDATE SceneGeometry SET ItemName = 'ViewButtonPlacementArea' WHERE ItemName = 'LocationButtonPlacementArea';");
        }
        var indexes = new Dictionary<string, string>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT name, sql FROM sqlite_schema WHERE type = 'index' AND sql IS NOT NULL;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (reader.GetString(0).Contains("Location", StringComparison.Ordinal))
                {
                    indexes.Add(reader.GetString(0), reader.GetString(1));
                }
            }
        }
        foreach (var index in indexes)
        {
            string newName = index.Key.Replace("Location", "View", StringComparison.Ordinal);
            Execute(connection, transaction, $"DROP INDEX {Quote(index.Key)};");
            Execute(connection, transaction, index.Value.Replace(index.Key, newName, StringComparison.Ordinal));
        }
    }

    private static List<string> GetTables(SqliteConnection connection, SqliteTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT name FROM sqlite_schema WHERE type = 'table' AND name NOT LIKE 'sqlite_%';";
        using var reader = command.ExecuteReader();
        var tables = new List<string>();
        while (reader.Read())
        {
            tables.Add(reader.GetString(0));
        }
        return tables;
    }

    private static List<string> GetColumns(SqliteConnection connection, SqliteTransaction? transaction, string table)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"PRAGMA table_info({Quote(table)});";
        using var reader = command.ExecuteReader();
        var columns = new List<string>();
        while (reader.Read())
        {
            columns.Add(reader.GetString(1));
        }
        return columns;
    }

    private static string Quote(string identifier)
    {
        return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }
}
