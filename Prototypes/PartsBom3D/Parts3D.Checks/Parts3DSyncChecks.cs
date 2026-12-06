using System.IO;
using Catori.Studio.Dev.Data.Data;
using Microsoft.Data.Sqlite;
namespace BuildingDesigner.Checks;
public static class Parts3DSyncChecks
{
    public static void Run(Action<bool, string> check)
    {
        string folder = Path.Combine(Environment.CurrentDirectory, "Parts3DAcceptance");
        string source = Path.Combine(folder, "sync-source-" + Guid.NewGuid() + ".db");
        string target = Path.Combine(folder, "sync-target-" + Guid.NewGuid() + ".db");
        File.Copy(File.ReadAllText(Path.Combine(folder, "database-path.txt")), source);
        File.Copy(source, target);
        var catalog = new ProductBomDesignerService(source);
        var raw = catalog.GetParts().Single(part => part.PartName == "RenamedBlock");
        Execute(target, "CREATE TABLE ViewProductionAssetPart(location_layout_item_id INTEGER PRIMARY KEY,part_id INTEGER NOT NULL); ALTER TABLE Parts ADD COLUMN TargetOnly TEXT DEFAULT 'retained-default'; UPDATE Parts SET part_id=999 WHERE part_id=" + raw.PartId + "; UPDATE Bill_of_Materials SET child_part_id=999 WHERE child_part_id=" + raw.PartId + "; UPDATE PartBomLayoutItem SET child_part_id=999 WHERE child_part_id=" + raw.PartId + "; INSERT INTO ViewProductionAssetPart VALUES(100,999);");
        raw.PartName = "StableKeyRenamedAgain";
        catalog.SavePart(raw);
        new ProductDataSyncService().Copy(source, target);
        using (var connection = new SqliteConnection("Data Source=" + target))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT a.part_id,p.part_name,p.part_key,p.visual_3d_json,p.TargetOnly FROM ViewProductionAssetPart a JOIN Parts p ON p.part_id=a.part_id WHERE a.location_layout_item_id=100;";
            using var reader = command.ExecuteReader();
            check(reader.Read() && reader.GetInt32(0) == raw.PartId && reader.GetString(1) == raw.PartName && Guid.Parse(reader.GetString(2)) == raw.PartKey && reader.GetString(3) == raw.Visual3DJson && reader.GetString(4) == "retained-default", "Catalog sync uses stable keys across renames/ID differences and explicit columns across schema differences");
        }
        Execute(target, "INSERT INTO ViewProductionAssetPart VALUES(101,1);");
        Execute(source, "DELETE FROM Parts WHERE part_id=1;");
        bool rejected = false;
        try
        {
            new ProductDataSyncService().Copy(source, target);
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }
        using (var connection = new SqliteConnection("Data Source=" + target))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM Parts WHERE part_id=1;";
            check(rejected && Convert.ToInt32(command.ExecuteScalar()) == 1, "Deleting an assigned catalog part aborts synchronization and rolls back target data");
        }
        check(new Part3DAssetStore(target).Read().Recipes.Single(part => part.PartKey == raw.PartKey).Visual is not null, "Synchronized catalogs retain executable 3D visual definitions");
    }
    private static void Execute(string database, string sql)
    {
        using var connection = new SqliteConnection("Data Source=" + database);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "PRAGMA defer_foreign_keys=ON;" + sql;
        command.ExecuteNonQuery();
        transaction.Commit();
    }
}
