using Microsoft.Data.Sqlite;
namespace Catori.Studio.Dev.Data.Data;
public static class Part3DSchema
{
    public static void Ensure(string databasePath)
    {
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true }.ToString());
        connection.Open();
        using var transaction = connection.BeginTransaction();
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var read = connection.CreateCommand())
        {
            read.Transaction = transaction;
            read.CommandText = "PRAGMA table_info(Parts);";
            using var reader = read.ExecuteReader();
            while (reader.Read())
            {
                columns.Add(reader.GetString(1));
            }
        }
        if (columns.Count == 0)
        {
            throw new InvalidOperationException("Create the existing Parts catalog before enabling 3D parts.");
        }
        foreach (var column in new[] { "part_key", "visual_3d_json", "assembly_3d_json", "quantity_kind" })
        {
            if (!columns.Contains(column))
            {
                using var alter = connection.CreateCommand();
                alter.Transaction = transaction;
                alter.CommandText = "ALTER TABLE Parts ADD COLUMN " + column + " TEXT NOT NULL DEFAULT '" + (column == "quantity_kind" ? "Discrete" : "") + "';";
                alter.ExecuteNonQuery();
            }
        }
        var ids = new List<int>();
        using (var read = connection.CreateCommand())
        {
            read.Transaction = transaction;
            read.CommandText = "SELECT part_id FROM Parts WHERE part_key='' OR part_key IS NULL;";
            using var reader = read.ExecuteReader();
            while (reader.Read())
            {
                ids.Add(reader.GetInt32(0));
            }
        }
        foreach (int id in ids)
        {
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE Parts SET part_key=@Key WHERE part_id=@Id;";
            update.Parameters.AddWithValue("@Key", Guid.NewGuid().ToString());
            update.Parameters.AddWithValue("@Id", id);
            update.ExecuteNonQuery();
        }
        using var index = connection.CreateCommand();
        index.Transaction = transaction;
        index.CommandText = "CREATE UNIQUE INDEX IF NOT EXISTS IX_Parts_PartKey ON Parts(part_key);";
        index.ExecuteNonQuery();
        transaction.Commit();
    }
}
