using System.Text.Json;
using Microsoft.Data.Sqlite;
namespace Catori.Studio.Dev.Data.Data;
public sealed class ViewWorldPathRepository
{
    private readonly string connectionString;
    public ViewWorldPathRepository(string? databasePath = null)
    {
        connectionString = databasePath is null ? SqlHelper.GetConnectionString()
            : new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true }.ToString();
    }
    public void Save(long viewId, string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        bool valid = root.ValueKind == JsonValueKind.Array
            || root.ValueKind == JsonValueKind.Object && root.TryGetProperty("Paths", out var paths) && paths.ValueKind == JsonValueKind.Array
                && (!root.TryGetProperty("ActionZones", out var zones) || zones.ValueKind == JsonValueKind.Array)
                && (!root.TryGetProperty("AvatarIds", out var avatars) || avatars.ValueKind == JsonValueKind.Array);
        if (!valid)
        {
            throw new ArgumentException("World paths must be an array or a Paths/ActionZones document.");
        }
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        ViewWorldSchema.Ensure(connection);
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE View SET WorldPathsJson=$json WHERE ViewId=$view AND WorldType=2;";
        command.Parameters.AddWithValue("$view", viewId);
        command.Parameters.AddWithValue("$json", json);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("Save paths to an existing 3D View.");
        }
    }
}
