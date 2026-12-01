using Microsoft.Data.Sqlite;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.Data.Repositories;

public sealed class RouteRepository
{
    private readonly string _connectionString;
    public RouteRepository()
    {
        _connectionString = SqlHelper.GetConnectionString();
    }
    public List<RouteEntity> GetAll()
    {
        using var connection = Open(); using var command = connection.CreateCommand();
        command.CommandText = "SELECT \"RouteId\",\"ViewId\",\"RouteName\",\"Description\",\"IsEnabled\" FROM \"Route\";";
        using var reader = command.ExecuteReader(); var result = new List<RouteEntity>();
        while (reader.Read()) result.Add(Read(reader)); return result;
    }
    public List<RouteEntity> GetByViewId(long locationid)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT \"RouteId\",\"ViewId\",\"RouteName\",\"Description\",\"IsEnabled\" FROM \"Route\" WHERE \"ViewId\"=@ViewId;";
        command.Parameters.AddWithValue("@ViewId", locationid);
        using var reader = command.ExecuteReader(); 
        var result = new List<RouteEntity>();
        while (reader.Read()) 
            result.Add(Read(reader)); 
        return result;
    }
    public RouteEntity? GetById(long id)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT \"RouteId\",\"ViewId\",\"RouteName\",\"Description\",\"IsEnabled\" FROM \"Route\" WHERE \"RouteId\"=@Id LIMIT 1;";
        command.Parameters.AddWithValue("@Id", id);
        using var reader = command.ExecuteReader(); return reader.Read() ? Read(reader) : null;
    }
    public void Insert(RouteEntity item)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO Route (ViewId, RouteName, Description, IsEnabled) VALUES (@ViewId, @RouteName, @Description, @IsEnabled) RETURNING RouteId;";
        AddParameters(command, item);
        item.RouteId = Convert.ToInt64(command.ExecuteScalar());
    }
    public void Update(RouteEntity item)
    {
        using var connection = Open(); using var command = connection.CreateCommand(); command.CommandText = "UPDATE \"Route\" SET \"ViewId\"=@ViewId,\"RouteName\"=@RouteName,\"Description\"=@Description,\"IsEnabled\"=@IsEnabled WHERE \"RouteId\"=@RouteId;"; AddParameters(command, item); command.ExecuteNonQuery();
    }
    public void Delete(long id)
    {
        using var connection = Open(); using var command = connection.CreateCommand(); command.CommandText = "DELETE FROM \"Route\" WHERE \"RouteId\"=@Id;"; command.Parameters.AddWithValue("@Id", id); command.ExecuteNonQuery();
    }
    private static RouteEntity Read(SqliteDataReader reader) => new()
    {
        RouteId = reader.GetInt64(reader.GetOrdinal("RouteId")),
        ViewId = reader.GetInt64(reader.GetOrdinal("ViewId")),
        RouteName = reader.GetString(reader.GetOrdinal("RouteName")),
        Description = reader.GetString(reader.GetOrdinal("Description")),
        IsEnabled = reader.GetInt64(reader.GetOrdinal("IsEnabled")),
    };
    private static void AddParameters(SqliteCommand command, RouteEntity item)
    {
        command.Parameters.AddWithValue("@RouteId", (object?)item.RouteId ?? DBNull.Value);
        command.Parameters.AddWithValue("@ViewId", (object?)item.ViewId ?? DBNull.Value);
        command.Parameters.AddWithValue("@RouteName", (object?)item.RouteName ?? DBNull.Value);
        command.Parameters.AddWithValue("@Description", (object?)item.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@IsEnabled", (object?)item.IsEnabled ?? DBNull.Value);
    }
    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }
}

