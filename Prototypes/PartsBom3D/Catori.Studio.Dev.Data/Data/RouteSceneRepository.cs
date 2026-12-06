using Microsoft.Data.Sqlite;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.Data.Repositories;

public sealed class RouteSceneRepository
{
    private readonly string _connectionString;
    public RouteSceneRepository()
    {
        _connectionString = SqlHelper.GetConnectionString();
    }
    public List<RouteSceneEntity> GetAll()
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText="SELECT \"RouteSceneId\",\"RouteId\",\"LayoutSceneId\",\"Sequence\" FROM \"RouteScene\";";
        using var reader=command.ExecuteReader();var result=new List<RouteSceneEntity>();
        while(reader.Read())result.Add(Read(reader));return result;
    }
    public RouteSceneEntity? GetById(long id)
    {
        using var connection=Open();
        using var command=connection.CreateCommand();
        command.CommandText="SELECT \"RouteSceneId\",\"RouteId\",\"LayoutSceneId\",\"Sequence\" FROM \"RouteScene\" WHERE \"RouteSceneId\"=@Id LIMIT 1;";
        command.Parameters.AddWithValue("@Id",id);
        using var reader=command.ExecuteReader();
        return reader.Read()?Read(reader):null;
    }
    public List<RouteSceneEntity>? GetByRouteId(long RouteId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT \"RouteSceneId\",\"RouteId\",\"LayoutSceneId\",\"Sequence\" FROM \"RouteScene\" WHERE \"RouteId\"=@RouteId ;";
        command.Parameters.AddWithValue("@RouteId", RouteId);
        using var reader = command.ExecuteReader();

        var result = new List<RouteSceneEntity>();

        while (reader.Read())
        {
            result.Add(Read(reader));
        }
        return result;
    }
    public void SaveForRoute(long routeId, IReadOnlyList<long> orderedSceneIds)
    {
        ArgumentNullException.ThrowIfNull(orderedSceneIds);
        if (orderedSceneIds.Any(id => id <= 0) || orderedSceneIds.Distinct().Count() != orderedSceneIds.Count)
        {
            throw new ArgumentException("Route scenes must be saved scenes without duplicates.", nameof(orderedSceneIds));
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(*) FROM Route WHERE RouteId = @RouteId;";
        command.Parameters.AddWithValue("@RouteId", routeId);
        if (Convert.ToInt64(command.ExecuteScalar()) != 1)
        {
            throw new InvalidOperationException("Save the route before saving its scene layout.");
        }
        foreach (long sceneId in orderedSceneIds)
        {
            command.CommandText = "SELECT COUNT(*) FROM ViewScene WHERE LayoutSceneId = @SceneId;";
            command.Parameters.Clear();
            command.Parameters.AddWithValue("@SceneId", sceneId);
            if (Convert.ToInt64(command.ExecuteScalar()) != 1)
            {
                throw new InvalidOperationException("A selected scene no longer exists. Reopen the route and try again.");
            }
        }
        command.Parameters.Clear();
        command.Parameters.AddWithValue("@RouteId", routeId);
        command.CommandText = "DELETE FROM RouteScene WHERE RouteId = @RouteId;";
        command.ExecuteNonQuery();
        int sequence = 0;
        foreach (long sceneId in orderedSceneIds)
        {
            sequence++;
            command.CommandText = "INSERT INTO RouteScene (RouteId, LayoutSceneId, Sequence) VALUES (@RouteId, @SceneId, @Sequence);";
            command.Parameters.Clear();
            command.Parameters.AddWithValue("@RouteId", routeId);
            command.Parameters.AddWithValue("@SceneId", sceneId);
            command.Parameters.AddWithValue("@Sequence", sequence);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }
    public void Insert(RouteSceneEntity item)
    {
        using var connection=Open();using var command=connection.CreateCommand();command.CommandText="INSERT INTO \"RouteScene\" (\"RouteSceneId\",\"RouteId\",\"LayoutSceneId\",\"Sequence\") VALUES (@RouteSceneId,@RouteId,@LayoutSceneId,@Sequence);";AddParameters(command,item);command.ExecuteNonQuery();
    }
    public void Update(RouteSceneEntity item)
    {
        using var connection=Open();using var command=connection.CreateCommand();command.CommandText="UPDATE \"RouteScene\" SET \"RouteId\"=@RouteId,\"LayoutSceneId\"=@LayoutSceneId,\"Sequence\"=@Sequence WHERE \"RouteSceneId\"=@RouteSceneId;";AddParameters(command,item);command.ExecuteNonQuery();
    }
    public void Delete(long id)
    {
        using var connection=Open();using var command=connection.CreateCommand();command.CommandText="DELETE FROM \"RouteScene\" WHERE \"RouteSceneId\"=@Id;";command.Parameters.AddWithValue("@Id",id);command.ExecuteNonQuery();
    }
    private static RouteSceneEntity Read(SqliteDataReader reader)=>new()
    {
        RouteSceneId=reader.GetInt64(reader.GetOrdinal("RouteSceneId")),
        RouteId=reader.GetInt64(reader.GetOrdinal("RouteId")),
        LayoutSceneId=reader.GetInt64(reader.GetOrdinal("LayoutSceneId")),
        Sequence=reader.GetInt64(reader.GetOrdinal("Sequence")),
    };
    private static void AddParameters(SqliteCommand command,RouteSceneEntity item)
    {
        command.Parameters.AddWithValue("@RouteSceneId",(object?)item.RouteSceneId??DBNull.Value);
        command.Parameters.AddWithValue("@RouteId",(object?)item.RouteId??DBNull.Value);
        command.Parameters.AddWithValue("@LayoutSceneId",(object?)item.LayoutSceneId??DBNull.Value);
        command.Parameters.AddWithValue("@Sequence",(object?)item.Sequence??DBNull.Value);
    }
    private SqliteConnection Open(){var connection=new SqliteConnection(_connectionString);connection.Open();return connection;}
}

