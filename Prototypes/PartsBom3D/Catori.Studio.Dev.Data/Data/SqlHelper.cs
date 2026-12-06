using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data
{
    public class SqlHelper
    {
        private const string DatabaseFolder = @"C:\StudioData\Databases";
        private const string DatabaseFileName = "Catori.Studio.Dev.db";

        public static string GetDatabasePath()
        {
            string databasePath = Path.Combine(
                DatabaseFolder,DatabaseFileName);

            if (!File.Exists(databasePath))
            {
                throw new FileNotFoundException(
                    $"Catori database was not found: {databasePath}",
                    databasePath);
            }

            ViewDesignerSchemaMigration.Ensure(databasePath);
            return databasePath;
        }

        public static string GetConnectionString()
        {
            string cstr = new SqliteConnectionStringBuilder
            {
                DataSource = GetDatabasePath(),
                ForeignKeys = true
            }.ToString();
            return cstr;
        }
       public static SqliteConnection GetConnection()
        {
            return new SqliteConnection(GetConnectionString());
        }
    }
}
