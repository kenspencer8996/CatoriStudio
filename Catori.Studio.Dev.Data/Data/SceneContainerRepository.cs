using Microsoft.Data.Sqlite;
using System.Text.Json;
using System.Text.RegularExpressions;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.Data.Repositories;

public sealed class SceneContainerRepository
{
    readonly string connectionString;
    readonly string locationColumn;

    public SceneContainerRepository(string? databasePath = null)
    {
        connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath ?? SqlHelper.GetDatabasePath(), ForeignKeys = true }.ToString();
        SceneContainerSchema.Ensure(connectionString);
        using var connection = Open();
        locationColumn = SceneContainerSchema.LocationColumn(connection);
    }

    public List<SceneContainerEntity> GetByScene(long sceneId)
    {
        using var connection = Open();
        using var command = new SqliteCommand($"SELECT SceneContainerId,SceneId,Name,{locationColumn},Description FROM SceneContainer WHERE SceneId=@Scene ORDER BY Name;", connection);
        command.Parameters.AddWithValue("@Scene", sceneId);
        using var reader = command.ExecuteReader();
        var items = new List<SceneContainerEntity>();
        while (reader.Read())
        {
            items.Add(new SceneContainerEntity { SceneContainerId = reader.GetInt64(0), SceneId = reader.GetInt64(1), Name = reader.GetString(2), LocationJSON = reader.GetString(3), Description = reader.IsDBNull(4) ? "" : reader.GetString(4) });
        }
        return items;
    }

    public void Save(SceneContainerEntity item)
    {
        var location = item.Location;
        if (!Regex.IsMatch(item.Name, "^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            throw new ArgumentException("Use letters, digits and underscores; start the container name with a letter or underscore.");
        }
        if (!double.IsFinite(location.X) || !double.IsFinite(location.Y) || !double.IsFinite(location.Width)
            || !double.IsFinite(location.Height) || location.Width <= 0 || location.Height <= 0 || !double.IsFinite(location.RotationDegrees))
        {
            throw new ArgumentException("A container needs positive dimensions and finite coordinates. Rotation must be finite.");
        }
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var duplicate = new SqliteCommand("SELECT 1 FROM SceneContainer WHERE SceneId=@Scene AND Name=@Name AND SceneContainerId<>@Id LIMIT 1;", connection, transaction);
        duplicate.Parameters.AddWithValue("@Scene", item.SceneId);
        duplicate.Parameters.AddWithValue("@Name", item.Name);
        duplicate.Parameters.AddWithValue("@Id", item.SceneContainerId);
        if (duplicate.ExecuteScalar() != null)
        {
            throw new ArgumentException($"A container named '{item.Name}' already exists in this scene. Select that container to edit it, or choose another name.");
        }
        if (item.SceneContainerId != 0)
        {
            var previous = ViewDesignerTool.Objects.Data.SceneContainerCoordinates.Offset(connection, transaction, item.SceneContainerId);
            SceneContainerRotationWriter.Apply(connection, transaction, item.SceneContainerId, previous, location);
        }
        using var command = new SqliteCommand(item.SceneContainerId == 0
            ? $"INSERT INTO SceneContainer(SceneId,Name,Description,{locationColumn}) VALUES(@Scene,@Name,@Description,@Location); SELECT last_insert_rowid();"
            : $"UPDATE SceneContainer SET Name=@Name,Description=@Description,{locationColumn}=@Location WHERE SceneContainerId=@Id AND SceneId=@Scene RETURNING SceneContainerId;", connection, transaction);
        command.Parameters.AddWithValue("@Id", item.SceneContainerId);
        command.Parameters.AddWithValue("@Scene", item.SceneId);
        command.Parameters.AddWithValue("@Name", item.Name);
        command.Parameters.AddWithValue("@Location", item.LocationJSON);
        command.Parameters.AddWithValue("@Description", item.Description);
        item.SceneContainerId = Convert.ToInt64(command.ExecuteScalar() ?? throw new InvalidOperationException("The container no longer exists."));
        transaction.Commit();
    }

    public void Reparent(long itemId, long? containerId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        Reparent(connection, transaction, itemId, containerId);
        transaction.Commit();
    }

    private static void Reparent(SqliteConnection connection, SqliteTransaction transaction, long itemId, long? containerId)
    {
        var old = ViewDesignerTool.Objects.Data.SceneContainerCoordinates.ItemOffset(connection, transaction, itemId);
        var next = ViewDesignerTool.Objects.Data.SceneContainerCoordinates.Offset(connection, transaction, containerId);
        foreach (string sql in new[]
        {
            "UPDATE SceneGeometry SET SceneContainerId=@Parent,X=X+@Dx,Y=Y+@Dy WHERE SceneGeometryId=@Id;",
            "UPDATE SceneControl SET SceneContainerId=@Parent,Left=Left+@Dx,Top=Top+@Dy WHERE SceneControlId=@Id;",
            "UPDATE ViewPoint SET X=X+@Dx,Y=Y+@Dy WHERE SceneGeometryId=@Id;"
        })
        {
            using var command = new SqliteCommand(sql, connection, transaction);
            command.Parameters.AddWithValue("@Parent", (object?)containerId ?? DBNull.Value);
            command.Parameters.AddWithValue("@Dx", old.X - next.X);
            command.Parameters.AddWithValue("@Dy", old.Y - next.Y);
            command.Parameters.AddWithValue("@Id", itemId);
            command.ExecuteNonQuery();
        }
    }

    public void Delete(long id, bool deleteChildren)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var children = new List<long>();
        using (var query = new SqliteCommand("SELECT SceneGeometryId FROM SceneItemView WHERE SceneContainerId=@Id;", connection, transaction))
        {
            query.Parameters.AddWithValue("@Id", id);
            using var reader = query.ExecuteReader();
            while (reader.Read())
            {
                children.Add(reader.GetInt64(0));
            }
        }
        foreach (long child in children)
        {
            if (deleteChildren)
            {
                using var remove = new SqliteCommand("DELETE FROM SceneItem WHERE SceneItemId=@Id;", connection, transaction);
                remove.Parameters.AddWithValue("@Id", child);
                remove.ExecuteNonQuery();
            }
            else
            {
                Reparent(connection, transaction, child, null);
            }
        }
        using var command = new SqliteCommand("DELETE FROM SceneContainer WHERE SceneContainerId=@Id;", connection, transaction);
        command.Parameters.AddWithValue("@Id", id);
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }
}




