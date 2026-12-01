using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public sealed class ProductDataSyncService
{
    private static readonly string[] Tables =
    [
        "Products",
        "Parts",
        "ProductValue",
        "Bill_of_Materials",
        "PartBomLayoutItem"
    ];

    public void Copy(string sourceDatabasePath, string targetDatabasePath)
    {
        ValidatePath(sourceDatabasePath, nameof(sourceDatabasePath));
        ValidatePath(targetDatabasePath, nameof(targetDatabasePath));
        if (Path.GetFullPath(sourceDatabasePath).Equals(Path.GetFullPath(targetDatabasePath), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The source and target databases must be different files.");

        using var connection = new SqliteConnection($"Data Source={targetDatabasePath}");
        connection.Open();
        using (var attach = connection.CreateCommand())
        {
            attach.CommandText = "ATTACH DATABASE @SourcePath AS sourceDb;";
            attach.Parameters.AddWithValue("@SourcePath", sourceDatabasePath);
            attach.ExecuteNonQuery();
        }

        using var transaction = connection.BeginTransaction();
        try
        {
            Execute(connection, transaction, "PRAGMA defer_foreign_keys = ON;");
            PreserveRuntimePartReferences(connection,transaction);
            foreach (var table in Tables)
            {
                EnsureTargetTable(connection, transaction, table);
                Execute(connection, transaction, $"DELETE FROM main.\"{table}\";");
                Execute(connection, transaction, $"INSERT INTO main.\"{table}\" SELECT * FROM sourceDb.\"{table}\";");
            }
            RestoreRuntimePartReferences(connection,transaction);
            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static void PreserveRuntimePartReferences(SqliteConnection connection,SqliteTransaction transaction)
    {
        Execute(connection,transaction,@"CREATE TEMP TABLE RuntimeAssetPartReference AS
SELECT assignment.location_layout_item_id,part.part_name
FROM main.ViewProductionAssetPart assignment
JOIN main.Parts part ON part.part_id=assignment.part_id;");
        Execute(connection,transaction,@"CREATE TEMP TABLE RuntimeRobotOutputReference AS
SELECT assignment.RobotLayoutItemId,part.part_name
FROM main.RobotPathAssignment assignment
JOIN main.Parts part ON part.part_id=assignment.OutputPartId
WHERE assignment.OutputPartId IS NOT NULL;");
    }

    private static void RestoreRuntimePartReferences(SqliteConnection connection,SqliteTransaction transaction)
    {
        Execute(connection,transaction,@"UPDATE main.ViewProductionAssetPart
SET part_id=(SELECT part.part_id FROM RuntimeAssetPartReference saved
JOIN main.Parts part ON lower(part.part_name)=lower(saved.part_name)
WHERE saved.location_layout_item_id=ViewProductionAssetPart.location_layout_item_id LIMIT 1)
WHERE location_layout_item_id IN (SELECT location_layout_item_id FROM RuntimeAssetPartReference);" );
        Execute(connection,transaction,@"UPDATE main.RobotPathAssignment
SET OutputPartId=(SELECT part.part_id FROM RuntimeRobotOutputReference saved
JOIN main.Parts part ON lower(part.part_name)=lower(saved.part_name)
WHERE saved.RobotLayoutItemId=RobotPathAssignment.RobotLayoutItemId LIMIT 1)
WHERE RobotLayoutItemId IN (SELECT RobotLayoutItemId FROM RuntimeRobotOutputReference);" );
        Execute(connection,transaction,@"UPDATE main.Products SET part_id=(
SELECT part.part_id FROM main.Parts part WHERE lower(part.part_name)=lower(Products.product_name) LIMIT 1)
WHERE part_id IS NULL;" );
        Execute(connection,transaction,"DROP TABLE RuntimeAssetPartReference;");
        Execute(connection,transaction,"DROP TABLE RuntimeRobotOutputReference;");
    }

    private static void EnsureTargetTable(SqliteConnection connection, SqliteTransaction transaction, string table)
    {
        using var sourceSchema = connection.CreateCommand();
        sourceSchema.Transaction = transaction;
        sourceSchema.CommandText = "SELECT sql FROM sourceDb.sqlite_schema WHERE type = 'table' AND name = @TableName;";
        sourceSchema.Parameters.AddWithValue("@TableName", table);
        string? createSql = sourceSchema.ExecuteScalar() as string;
        if (string.IsNullOrWhiteSpace(createSql))
            throw new InvalidOperationException($"Source database does not contain the {table} table.");

        using var targetExists = connection.CreateCommand();
        targetExists.Transaction = transaction;
        targetExists.CommandText = "SELECT 1 FROM main.sqlite_schema WHERE type = 'table' AND name = @TableName;";
        targetExists.Parameters.AddWithValue("@TableName", table);
        if (targetExists.ExecuteScalar() == null)
            Execute(connection, transaction, createSql);
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void ValidatePath(string path, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            throw new FileNotFoundException("Database file was not found.", path, null);
    }
}
