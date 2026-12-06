using Catori.Studio.Dev.Data.Entities;
using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Repositories;

public sealed class RouteSceneLayoutRepository
{
    private readonly string _connectionString;

    public RouteSceneLayoutRepository()
        : this(SqlHelper.GetConnectionString())
    {
    }

    public RouteSceneLayoutRepository(string connectionString)
    {
        _connectionString = connectionString;
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS RouteScenePosition (
                RouteId INTEGER NOT NULL REFERENCES Route(RouteId) ON DELETE CASCADE,
                LayoutSceneId INTEGER NOT NULL REFERENCES ViewScene(LayoutSceneId) ON DELETE CASCADE,
                X REAL NOT NULL,
                Y REAL NOT NULL,
                PRIMARY KEY (RouteId, LayoutSceneId)
            );
            """;
        command.ExecuteNonQuery();
    }

    public List<RouteScenePositionEntity> GetForRoute(long routeId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT LayoutSceneId, X, Y FROM RouteScenePosition WHERE RouteId = @RouteId;";
        command.Parameters.AddWithValue("@RouteId", routeId);
        using var reader = command.ExecuteReader();
        var positions = new List<RouteScenePositionEntity>();
        while (reader.Read())
        {
            positions.Add(new RouteScenePositionEntity
            {
                LayoutSceneId = reader.GetInt64(0),
                X = reader.GetDouble(1),
                Y = reader.GetDouble(2)
            });
        }
        return positions;
    }

    public void SaveForRoute(long routeId, IReadOnlyCollection<RouteScenePositionEntity> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);
        if (positions.Any(position => position.LayoutSceneId <= 0
            || !double.IsFinite(position.X) || !double.IsFinite(position.Y)
            || position.X < 0 || position.Y < 0)
            || positions.Select(position => position.LayoutSceneId).Distinct().Count() != positions.Count)
        {
            throw new ArgumentException("Scene positions must have unique saved scene IDs and finite, nonnegative coordinates.", nameof(positions));
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(*) FROM Route WHERE RouteId = @RouteId;";
        command.Parameters.AddWithValue("@RouteId", routeId);
        if (Convert.ToInt64(command.ExecuteScalar()) != 1)
        {
            throw new InvalidOperationException("Save the route before saving its scene positions.");
        }
        command.CommandText = "DELETE FROM RouteScenePosition WHERE RouteId = @RouteId;";
        command.ExecuteNonQuery();
        foreach (var position in positions)
        {
            command.Parameters.Clear();
            command.Parameters.AddWithValue("@RouteId", routeId);
            command.Parameters.AddWithValue("@SceneId", position.LayoutSceneId);
            command.CommandText = """
                SELECT COUNT(*) FROM ViewScene s
                INNER JOIN Route r ON r.ViewId = s.LayoutItemId
                WHERE r.RouteId = @RouteId AND s.LayoutSceneId = @SceneId;
                """;
            if (Convert.ToInt64(command.ExecuteScalar()) != 1)
            {
                throw new InvalidOperationException("A positioned scene no longer belongs to this route's location.");
            }
            command.CommandText = """
                INSERT INTO RouteScenePosition (RouteId, LayoutSceneId, X, Y)
                VALUES (@RouteId, @SceneId, @X, @Y);
                """;
            command.Parameters.AddWithValue("@X", position.X);
            command.Parameters.AddWithValue("@Y", position.Y);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
}
