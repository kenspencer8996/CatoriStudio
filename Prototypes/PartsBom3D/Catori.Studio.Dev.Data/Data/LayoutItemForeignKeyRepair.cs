using Catori.Studio.Dev.Data;
using Microsoft.Data.Sqlite;
using System.Text.RegularExpressions;

namespace ViewDesignerTool.Objects.Data;

internal static class LayoutItemForeignKeyRepair
{
    // A manual table replacement left child foreign keys pointing at the removed table.
    // Rebuild only those children, retaining their data, indexes and triggers.
    public static void Repair()
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = SqlHelper.GetDatabasePath(),
            Mode = SqliteOpenMode.ReadWrite,
            ForeignKeys = false,
            Pooling = false
        }.ToString());
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var tables = new List<(string Name, string Sql)>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT name, sql FROM sqlite_master WHERE type='table' AND sql LIKE '%REFERENCES%ViewLayoutItem_Old%';";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                tables.Add((reader.GetString(0), reader.GetString(1)));
            }
        }
        foreach (var table in tables)
        {
            string temporary = "__SceneRepair_" + table.Name;
            var objects = new List<string>();
            using (var command = connection.CreateCommand())
            {
                command.Transaction = transaction;
                command.CommandText = "SELECT sql FROM sqlite_master WHERE tbl_name=$table AND type IN ('index','trigger') AND sql IS NOT NULL;";
                command.Parameters.AddWithValue("$table", table.Name);
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    objects.Add(reader.GetString(0));
                }
            }
            string definition = table.Sql[table.Sql.IndexOf('(')..];
            definition = Regex.Replace(definition,
                "(?i)(REFERENCES\\s+)[\\\"\\[`]?ViewLayoutItem_Old[\\\"\\]`]?",
                "$1\"ViewLayoutItem\"");
            Execute(connection, transaction, $"CREATE TABLE {Quote(temporary)} {definition}");
            Execute(connection, transaction, $"INSERT INTO {Quote(temporary)} SELECT * FROM {Quote(table.Name)};");
            Execute(connection, transaction, $"DROP TABLE {Quote(table.Name)};");
            Execute(connection, transaction, $"ALTER TABLE {Quote(temporary)} RENAME TO {Quote(table.Name)};");
            foreach (string sql in objects)
            {
                Execute(connection, transaction, sql);
            }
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
