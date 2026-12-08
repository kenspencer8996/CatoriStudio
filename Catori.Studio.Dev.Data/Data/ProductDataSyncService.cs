using Microsoft.Data.Sqlite;
namespace Catori.Studio.Dev.Data.Data;
public sealed class ProductDataSyncService
{
    private static readonly string[] Tables = { "Parts", "Products", "ProductValue", "Bill_of_Materials", "PartBomLayoutItem" };
    public void Copy(string sourceDatabasePath, string targetDatabasePath)
    {
        if (!File.Exists(sourceDatabasePath) || !File.Exists(targetDatabasePath))
        {
            throw new FileNotFoundException("Both source and target catalog databases must exist.");
        }
        if (Path.GetFullPath(sourceDatabasePath).Equals(Path.GetFullPath(targetDatabasePath), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The source and target databases must be different files.");
        }
        bool legacy = !HasPartKey(sourceDatabasePath) || !HasPartKey(targetDatabasePath);
        Part3DSchema.Ensure(sourceDatabasePath);
        Part3DSchema.Ensure(targetDatabasePath);
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = targetDatabasePath, ForeignKeys = true, Pooling = false }.ToString());
        connection.Open();
        using (var attach = connection.CreateCommand())
        {
            attach.CommandText = "ATTACH DATABASE @Source AS sourceDb;";
            attach.Parameters.AddWithValue("@Source", sourceDatabasePath);
            attach.ExecuteNonQuery();
        }
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "PRAGMA defer_foreign_keys=ON;");
        bool assetReferences = Exists(connection, transaction, "main", "ViewProductionAssetPart");
        bool robotReferences = Exists(connection, transaction, "main", "RobotPathAssignment");
        if (assetReferences)
        {
            SaveReferences(connection, transaction, "ViewProductionAssetPart", "location_layout_item_id", "part_id", "SavedAssetParts", legacy);
        }
        if (robotReferences)
        {
            SaveReferences(connection, transaction, "RobotPathAssignment", "RobotLayoutItemId", "OutputPartId", "SavedRobotParts", legacy);
        }
        foreach (string table in Tables)
        {
            if (!Exists(connection, transaction, "sourceDb", table))
            {
                if (table is "ProductValue" or "PartBomLayoutItem")
                {
                    continue;
                }
                throw new InvalidOperationException("Source catalog is missing " + table + ".");
            }
            if (!Exists(connection, transaction, "main", table))
            {
                using var schema = connection.CreateCommand();
                schema.Transaction = transaction;
                schema.CommandText = "SELECT sql FROM sourceDb.sqlite_schema WHERE type='table' AND name=@Table;";
                schema.Parameters.AddWithValue("@Table", table);
                Execute(connection, transaction, Convert.ToString(schema.ExecuteScalar())!);
            }
            var sourceColumns = Columns(connection, transaction, "sourceDb", table);
            var targetColumns = Columns(connection, transaction, "main", table);
            if (sourceColumns.Any(column => !targetColumns.Contains(column)))
            {
                throw new InvalidOperationException("Migrate target schema for " + table + " before synchronization.");
            }
            string columns = string.Join(",", sourceColumns.Select(Quote));
            Execute(connection, transaction, "DELETE FROM main." + Quote(table) + ";");
            Execute(connection, transaction, "INSERT INTO main." + Quote(table) + " (" + columns + ") SELECT " + columns + " FROM sourceDb." + Quote(table) + ";");
        }
        if (assetReferences)
        {
            Restore(connection, transaction, "ViewProductionAssetPart", "location_layout_item_id", "part_id", "SavedAssetParts");
        }
        if (robotReferences)
        {
            Restore(connection, transaction, "RobotPathAssignment", "RobotLayoutItemId", "OutputPartId", "SavedRobotParts");
        }
        _ = Part3DAssetStore.Read(connection, transaction);
        transaction.Commit();
    }
    private static void SaveReferences(SqliteConnection connection, SqliteTransaction transaction, string table, string owner, string part, string saved, bool legacy)
    {
        string key = legacy
            ? "COALESCE((SELECT s.part_key FROM sourceDb.Parts s WHERE s.part_key=p.part_key),(SELECT s.part_key FROM sourceDb.Parts s WHERE s.part_id=p.part_id AND lower(s.part_name)=lower(p.part_name)),p.part_key)"
            : "p.part_key";
        Execute(connection, transaction, "CREATE TEMP TABLE " + saved + " AS SELECT a." + Quote(owner) + " AS OwnerId," + key + " AS PartKey FROM main." + Quote(table) + " a JOIN main.Parts p ON p.part_id=a." + Quote(part) + " WHERE a." + Quote(part) + " IS NOT NULL;");
    }
    private static void Restore(SqliteConnection connection, SqliteTransaction transaction, string table, string owner, string part, string saved)
    {
        using var check = connection.CreateCommand();
        check.Transaction = transaction;
        check.CommandText = "SELECT COUNT(*) FROM " + saved + " s LEFT JOIN main.Parts p ON p.part_key=s.PartKey WHERE p.part_id IS NULL;";
        if (Convert.ToInt64(check.ExecuteScalar()) > 0)
        {
            throw new InvalidOperationException("A part still assigned in the target is missing from the source catalog. Resolve its assignment before synchronizing.");
        }
        Execute(connection, transaction, "UPDATE main." + Quote(table) + " SET " + Quote(part) + "=(SELECT p.part_id FROM " + saved + " s JOIN main.Parts p ON p.part_key=s.PartKey WHERE s.OwnerId=" + Quote(table) + "." + Quote(owner) + ") WHERE " + Quote(owner) + " IN (SELECT OwnerId FROM " + saved + ");");
    }
    private static bool HasPartKey(string filename)
    {
        using var connection = new SqliteConnection("Data Source=" + filename + ";Mode=ReadOnly");
        connection.Open();
        return Columns(connection, null, "main", "Parts").Contains("part_key");
    }
    private static List<string> Columns(SqliteConnection connection, SqliteTransaction? transaction, string schema, string table)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA " + schema + ".table_info(" + Quote(table) + ");";
        using var reader = command.ExecuteReader();
        var result = new List<string>();
        while (reader.Read())
        {
            result.Add(reader.GetString(1));
        }
        return result;
    }
    private static bool Exists(SqliteConnection connection, SqliteTransaction transaction, string schema, string table)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT 1 FROM " + schema + ".sqlite_schema WHERE type='table' AND name=@Name;";
        command.Parameters.AddWithValue("@Name", table);
        return command.ExecuteScalar() is not null;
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
