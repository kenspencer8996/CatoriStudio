using Microsoft.Data.Sqlite;
using System.Text.Json;
using Catori.Studio.Dev.Data.Entities;

namespace ViewDesignerTool.Objects.Data;

public static class SceneContainerCoordinates
{
    public static SceneContainerLocation Offset(SqliteConnection connection, SqliteTransaction? transaction, long? containerId)
    {
        if (containerId == null)
        {
            return new();
        }
        string column = Catori.Studio.Dev.Data.Data.SceneContainerSchema.LocationColumn(connection, transaction);
        using var command = new SqliteCommand($"SELECT {column} FROM SceneContainer WHERE SceneContainerId=@Id;", connection, transaction);
        command.Parameters.AddWithValue("@Id", containerId.Value);
        string json = command.ExecuteScalar() as string ?? throw new InvalidOperationException("The parent container no longer exists.");
        var location = JsonSerializer.Deserialize<SceneContainerLocation>(json)!;
        return location;
    }

    public static SceneContainerLocation ItemOffset(SqliteConnection connection, SqliteTransaction? transaction, long itemId)
    {
        using var command = new SqliteCommand("SELECT SceneContainerId FROM SceneItemView WHERE SceneGeometryId=@Id;", connection, transaction);
        command.Parameters.AddWithValue("@Id", itemId);
        object? value = command.ExecuteScalar();
        return Offset(connection, transaction, value == null || value == DBNull.Value ? null : Convert.ToInt64(value));
    }
}

