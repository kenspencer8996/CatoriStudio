using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data;

public static class ViewDesignerSchemaMigration
{
    private static readonly object Gate = new();
    private static readonly HashSet<string> MigratedPaths = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> TableNames = new()
    {
        ["LayoutScene"] = "ViewScene",
        ["Location"] = "View",
        ["LocationViewPoint"] = "ViewPoint",
        ["LocationViewRelationship"] = "ViewRelationship",
        ["LocationViewComponentAssignment"] = "ViewComponentAssignment",
        ["LocationProductionAsset"] = "ViewProductionAsset",
        ["LocationProductionAssetPart"] = "ViewProductionAssetPart",
        ["StudioLayoutComponent"] = "StudioViewComponent",
        ["LocationLayoutPoint"] = "ViewPoint",
        ["LocationLayoutRelationship"] = "ViewRelationship",
        ["LocationLayoutComponentAssignment"] = "ViewComponentAssignment"
    };

    public static void Ensure(string databasePath)
    {
        lock (Gate)
        {
            if (MigratedPaths.Contains(databasePath))
            {
                return;
            }
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                ForeignKeys = true
            }.ToString());
            connection.Open();
            var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT name FROM sqlite_schema WHERE type = 'table';";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    tables.Add(reader.GetString(0));
                }
            }
            var pending = TableNames.Where(pair => tables.Contains(pair.Key)).ToList();
            if (pending.Count > 0 || ViewNamingSchemaMigration.NeedsMigration(connection))
            {
                foreach (var pair in pending)
                {
                    if (tables.Contains(pair.Value))
                    {
                        throw new InvalidOperationException($"Both '{pair.Key}' and '{pair.Value}' exist. Resolve the table conflict before migrating Studio.");
                    }
                }
                string backupPath = databasePath + ".before-viewdesigner-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".db";
                using (var backup = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = backupPath }.ToString()))
                {
                    backup.Open();
                    connection.BackupDatabase(backup);
                }
                using var transaction = connection.BeginTransaction();
                foreach (var pair in pending)
                {
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    command.CommandText = $"ALTER TABLE \"{pair.Key}\" RENAME TO \"{pair.Value}\";";
                    command.ExecuteNonQuery();
                }
                RenameIndexes(connection, transaction);
                ViewNamingSchemaMigration.Apply(connection, transaction);
                transaction.Commit();
            }
            MigratedPaths.Add(databasePath);
        }
    }

    private static void RenameIndexes(SqliteConnection connection, SqliteTransaction transaction)
    {
        var indexes = new Dictionary<string, string>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "SELECT name, sql FROM sqlite_schema WHERE type = 'index' AND sql IS NOT NULL;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                indexes.Add(reader.GetString(0), reader.GetString(1));
            }
        }
        foreach (var index in indexes)
        {
            string newName = index.Key;
            foreach (var pair in TableNames)
            {
                newName = System.Text.RegularExpressions.Regex.Replace(newName, "(?<![A-Za-z])" + pair.Key + "(?![A-Za-z])", pair.Value);
            }
            if (newName == index.Key)
            {
                continue;
            }
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = $"DROP INDEX \"{index.Key}\";";
            command.ExecuteNonQuery();
            command.CommandText = index.Value.Replace(index.Key, newName, StringComparison.Ordinal);
            command.ExecuteNonQuery();
        }
    }
}
