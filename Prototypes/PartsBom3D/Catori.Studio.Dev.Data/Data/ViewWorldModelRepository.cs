using Catori.Studio.Dev.Data.Entities;
using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public sealed class ViewWorldModelRepository
{
    private readonly string connectionString;
    public ViewWorldModelRepository(string? databasePath = null)
    {
        connectionString = databasePath is null ? SqlHelper.GetConnectionString()
            : new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true }.ToString();
        using var connection = Open();
        ViewWorldSchema.Ensure(connection);
    }
    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
    public List<ViewWorldModelEntity> GetForView(long viewId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT InstanceId,Name,ModelPath,SourceYUp,X,Y,Z,RotationX,RotationY,RotationZ,ScaleX,ScaleY,ScaleZ,IsVisible FROM ViewWorldModel WHERE ViewId=$view ORDER BY rowid;";
        command.Parameters.AddWithValue("$view", viewId);
        using var reader = command.ExecuteReader();
        var result = new List<ViewWorldModelEntity>();
        while (reader.Read())
        {
            result.Add(new ViewWorldModelEntity
            {
                InstanceId = Guid.Parse(reader.GetString(0)), ViewId = viewId,
                Name = reader.GetString(1), ModelPath = reader.GetString(2), SourceYUp = reader.GetBoolean(3),
                X = reader.GetDouble(4), Y = reader.GetDouble(5), Z = reader.GetDouble(6),
                RotationX = reader.GetDouble(7), RotationY = reader.GetDouble(8), RotationZ = reader.GetDouble(9),
                ScaleX = reader.GetDouble(10), ScaleY = reader.GetDouble(11), ScaleZ = reader.GetDouble(12), IsVisible = reader.GetBoolean(13)
            });
        }
        return result;
    }
    public void Save(long viewId, IEnumerable<ViewWorldModelEntity> models)
    {
        var data = models.ToList();
        if (data.Any(model => model.InstanceId == Guid.Empty || model.ViewId != viewId) || data.Select(model => model.InstanceId).Distinct().Count() != data.Count)
        {
            throw new ArgumentException("World models must have unique IDs and belong to the saved View.");
        }
        foreach (var model in data)
        {
            if (string.IsNullOrWhiteSpace(model.ModelPath) || new[] { model.X,model.Y,model.Z,model.RotationX,model.RotationY,model.RotationZ,model.ScaleX,model.ScaleY,model.ScaleZ }.Any(value => !double.IsFinite(value))
                || model.ScaleX <= 0 || model.ScaleY <= 0 || model.ScaleZ <= 0)
            {
                throw new ArgumentException("World models require an asset, finite transforms and positive scales.");
            }
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT WorldType FROM View WHERE ViewId=$view;";
        command.Parameters.AddWithValue("$view", viewId);
        if (Convert.ToInt32(command.ExecuteScalar()) != (int)ViewWorldType.ThreeDimensional)
        {
            throw new InvalidOperationException("Select a saved 3D View before saving its world.");
        }
        command.CommandText = "DELETE FROM ViewWorldModel WHERE ViewId=$view;";
        command.ExecuteNonQuery();
        foreach (var model in data)
        {
            command.Parameters.Clear();
            command.CommandText = "INSERT INTO ViewWorldModel(InstanceId,ViewId,Name,ModelPath,SourceYUp,X,Y,Z,RotationX,RotationY,RotationZ,ScaleX,ScaleY,ScaleZ,IsVisible) VALUES($id,$view,$name,$path,$up,$x,$y,$z,$rx,$ry,$rz,$sx,$sy,$sz,$visible);";
            command.Parameters.AddWithValue("$id", model.InstanceId.ToString());
            command.Parameters.AddWithValue("$view", viewId);
            command.Parameters.AddWithValue("$name", model.Name);
            command.Parameters.AddWithValue("$path", model.ModelPath);
            command.Parameters.AddWithValue("$up", model.SourceYUp);
            command.Parameters.AddWithValue("$x", model.X);
            command.Parameters.AddWithValue("$y", model.Y);
            command.Parameters.AddWithValue("$z", model.Z);
            command.Parameters.AddWithValue("$rx", model.RotationX);
            command.Parameters.AddWithValue("$ry", model.RotationY);
            command.Parameters.AddWithValue("$rz", model.RotationZ);
            command.Parameters.AddWithValue("$sx", model.ScaleX);
            command.Parameters.AddWithValue("$sy", model.ScaleY);
            command.Parameters.AddWithValue("$sz", model.ScaleZ);
            command.Parameters.AddWithValue("$visible", model.IsVisible);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }
}
