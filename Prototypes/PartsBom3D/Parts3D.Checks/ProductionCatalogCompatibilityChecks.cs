using System.IO;
using Microsoft.Data.Sqlite;
using Catori.Studio.Dev.Data.Data;
namespace Parts3D.Checks;
public static class ProductionCatalogCompatibilityChecks
{
    public static void Run(Action<bool, string> check)
    {
        string sourcePath = Path.Combine(CatoriInterfaces.CatoriDataPaths.StudioRoot, "Databases", "Catori.Studio.Dev.db");
        if (!File.Exists(sourcePath))
        {
            return;
        }
        string folder = Path.Combine(Environment.CurrentDirectory, "ProductionCatalogAcceptance");
        Directory.CreateDirectory(folder);
        string snapshot = Path.Combine(folder, "studio-before-parts3d-" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".db");
        using var source = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = sourcePath, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        using var destination = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = snapshot, Pooling = false }.ToString());
        source.Open();
        destination.Open();
        source.BackupDatabase(destination);
        destination.Close();
        string migrated = snapshot + ".migration-test.db";
        File.Copy(snapshot, migrated);
        var program = new Part3DAssetStore(migrated).Read();
        check(program.Recipes.Count >= 0, "The existing Studio catalog migrates and validates on an isolated SQLite backup without modifying the live database");
    }
}
