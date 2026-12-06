using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public static class ViewWorldSchema
{
    public static void Ensure(SqliteConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(*) FROM pragma_table_info('View') WHERE name='WorldType';";
        if (Convert.ToInt64(command.ExecuteScalar()) == 0)
        {
            command.CommandText = "ALTER TABLE View ADD COLUMN WorldType INTEGER NOT NULL DEFAULT 1 CHECK(WorldType IN (1,2));";
            command.ExecuteNonQuery();
        }
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS ViewWorldModel (
                InstanceId TEXT PRIMARY KEY NOT NULL,
                ViewId INTEGER NOT NULL REFERENCES View(ViewId) ON DELETE CASCADE,
                Name TEXT NOT NULL,
                ModelPath TEXT NOT NULL,
                SourceYUp INTEGER NOT NULL DEFAULT 1,
                X REAL NOT NULL DEFAULT 0, Y REAL NOT NULL DEFAULT 0, Z REAL NOT NULL DEFAULT 0,
                RotationX REAL NOT NULL DEFAULT 0, RotationY REAL NOT NULL DEFAULT 0, RotationZ REAL NOT NULL DEFAULT 0,
                ScaleX REAL NOT NULL DEFAULT 1 CHECK(ScaleX>0),
                ScaleY REAL NOT NULL DEFAULT 1 CHECK(ScaleY>0),
                ScaleZ REAL NOT NULL DEFAULT 1 CHECK(ScaleZ>0),
                IsVisible INTEGER NOT NULL DEFAULT 1
            );
            CREATE INDEX IF NOT EXISTS IX_ViewWorldModel_ViewId ON ViewWorldModel(ViewId);
            """;
        command.ExecuteNonQuery();
        command.CommandText = "SELECT COUNT(*) FROM pragma_table_info('View') WHERE name='WorldPathsJson';";
        if (Convert.ToInt64(command.ExecuteScalar()) == 0)
        {
            command.CommandText = "ALTER TABLE View ADD COLUMN WorldPathsJson TEXT NOT NULL DEFAULT '[]';";
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }
}
