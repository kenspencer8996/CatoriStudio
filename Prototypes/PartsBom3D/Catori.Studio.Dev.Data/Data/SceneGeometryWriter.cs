using Catori.Studio.Dev.Data;
using Microsoft.Data.Sqlite;
using System.Text.RegularExpressions;

namespace ViewDesignerTool.Objects.Data;

internal static class SceneGeometryWriter
{
    internal static long InsertSceneGeometry(SqliteConnection connection, SqliteTransaction? transaction, SceneGeometryEntity item, bool hasLegacyViewId)
    {
        bool isGeometry = SceneControlSchema.IsGeometry(item.ItemType);
        string table = isGeometry ? "SceneGeometry" : "SceneControl";
        string idColumn = isGeometry ? "SceneGeometryId" : "SceneControlId";
        if (item.SceneGeometryId == 0)
        {
            using var allocate = new SqliteCommand("INSERT INTO SceneItem(ItemKind) VALUES (@Kind); SELECT last_insert_rowid();", connection, transaction);
            allocate.Parameters.AddWithValue("@Kind", isGeometry ? "Geometry" : "Control");
            item.SceneGeometryId = Convert.ToInt64(allocate.ExecuteScalar());
        }
        string sql = @"
            INSERT INTO SceneGeometry
                (SceneGeometryId, ViewId, LayoutSceneId, ItemName, ItemType, X, Y, Z, Width, Height, RotationDegrees,
                 ZIndex, IsLocked, MetadataJson, MajorItemType, CreatedAt, UpdatedAt, Notes, Color, IsVisible,ItemDataJson,SceneContainerId)
            VALUES
                (@SceneGeometryId, @ViewId, @LayoutSceneId, @ItemName, @ItemType, @X, @Y, @Z, @Width, @Height, @RotationDegrees,
                 @ZIndex, @IsLocked, @MetadataJson, @MajorItemType, @CreatedAt, @UpdatedAt, @Notes, @Color, @IsVisible,@ItemDataJson,@SceneContainerId);
            ";

        if (!isGeometry)
        {
            sql = sql.Replace("ItemName, ItemType", "ItemName, ControlType, ItemType").Replace("@ItemName, @ItemType", "@ItemName, @ControlType, @ItemType");
        }
        sql = sql.Replace("INSERT INTO SceneGeometry", "INSERT INTO " + table).Replace("(SceneGeometryId,", "(" + idColumn + ",");
        if (!isGeometry)
        {
            item.ControlType = SceneControlTypeResolver.Resolve(item);
            sql = sql.Replace("LayoutSceneId", "SceneId").Replace("ItemName", "ControlName");
            sql = Regex.Replace(sql, @"\bX\b", "Left");
            sql = Regex.Replace(sql, @"\bY\b", "Top");
            sql = sql.Replace("@SceneId", "@LayoutSceneId").Replace("@ControlName", "@ItemName");
            sql = sql.Replace("@Left", "@X").Replace("@Top", "@Y");
        }
        ValidateItemScene(connection, transaction, item);
        if (!hasLegacyViewId)
        {
            sql = sql.Replace("ViewId, LayoutSceneId", "LayoutSceneId").Replace("ViewId, SceneId", "SceneId").Replace("@ViewId, @LayoutSceneId", "@LayoutSceneId");
        }
        using var command = new SqliteCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@SceneGeometryId", item.SceneGeometryId);
        AddSceneGeometryParameters(command, item);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException($"The layout item '{item.ItemName}' could not be inserted.");
        }
        return item.SceneGeometryId;
    }
    internal static bool UpdateSceneGeometry(SqliteConnection connection, SqliteTransaction? transaction, SceneGeometryEntity item, bool hasLegacyViewId)
    {
        bool isGeometry = SceneControlSchema.IsGeometry(item.ItemType);
        string table = isGeometry ? "SceneGeometry" : "SceneControl";
        string idColumn = isGeometry ? "SceneGeometryId" : "SceneControlId";
        using var stored = new SqliteCommand("SELECT ItemKind FROM SceneItem WHERE SceneItemId=@Id;", connection, transaction);
        stored.Parameters.AddWithValue("@Id", item.SceneGeometryId);
        string? kind = stored.ExecuteScalar() as string;
        if (kind is null)
        {
            return false;
        }
        if ((kind == "Geometry") != isGeometry)
        {
            if (transaction is null)
            {
                throw new InvalidOperationException("Changing the item category requires an atomic save.");
            }
            if (!isGeometry && item.CurrentPoints.Count > 0)
            {
                throw new InvalidOperationException("Clear geometry points before changing this item into a control.");
            }
            using var changeKind = new SqliteCommand("UPDATE SceneItem SET ItemKind=@Kind WHERE SceneItemId=@Id;", connection, transaction);
            changeKind.Parameters.AddWithValue("@Kind", isGeometry ? "Geometry" : "Control");
            changeKind.Parameters.AddWithValue("@Id", item.SceneGeometryId);
            changeKind.ExecuteNonQuery();
            InsertSceneGeometry(connection, transaction, item, hasLegacyViewId);
            string oldTable = isGeometry ? "SceneControl" : "SceneGeometry";
            string oldId = isGeometry ? "SceneControlId" : "SceneGeometryId";
            using var remove = new SqliteCommand($"DELETE FROM {oldTable} WHERE {oldId}=@Id;", connection, transaction);
            remove.Parameters.AddWithValue("@Id", item.SceneGeometryId);
            remove.ExecuteNonQuery();
            return true;
        }
        string sql = @"
            UPDATE SceneGeometry
            SET ViewId = @ViewId,
                LayoutSceneId = @LayoutSceneId,
                ItemName = @ItemName,
                ItemType = @ItemType,
                X = @X,
                Y = @Y,
                Z = @Z,
                Width = @Width,
                Height = @Height,
                RotationDegrees = @RotationDegrees,
                ZIndex = @ZIndex,
                IsLocked = @IsLocked,
                MetadataJson = @MetadataJson,
                MajorItemType = @MajorItemType,
                CreatedAt = @CreatedAt,
                UpdatedAt = @UpdatedAt,
                Notes = @Notes,
                Color = @Color,
                SceneContainerId = @SceneContainerId,
                ItemDataJson = @ItemDataJson,
                IsVisible = @IsVisible
            WHERE SceneGeometryId = @SceneGeometryId;";

        if (!isGeometry)
        {
            item.ControlType = SceneControlTypeResolver.Resolve(item);
            sql = sql.Replace("ItemType = @ItemType,", "ControlType = @ControlType,\n                ItemType = @ItemType,");
        }
        sql = sql.Replace("UPDATE SceneGeometry", "UPDATE " + table).Replace("WHERE SceneGeometryId =", "WHERE " + idColumn + " =");
        if (!isGeometry)
        {
            sql = sql.Replace("LayoutSceneId", "SceneId").Replace("ItemName", "ControlName");
            sql = Regex.Replace(sql, @"\bX\b", "Left");
            sql = Regex.Replace(sql, @"\bY\b", "Top");
            sql = sql.Replace("@SceneId", "@LayoutSceneId").Replace("@ControlName", "@ItemName");
            sql = sql.Replace("@Left", "@X").Replace("@Top", "@Y");
        }
        ValidateItemScene(connection, transaction, item);
        if (!hasLegacyViewId)
        {
            sql = sql.Replace("SET ViewId = @ViewId,", "SET");
        }
        using var command = new SqliteCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@SceneGeometryId", item.SceneGeometryId);
        AddSceneGeometryParameters(command, item);
        return command.ExecuteNonQuery() > 0;
    }

    internal static long InsertViewPoint(SqliteConnection connection, SqliteTransaction? transaction, SceneLayoutPointEntity point)
    {
        const string sql = @"
            INSERT INTO ViewPoint
                (SceneGeometryId, ViewId, PointIndex, PointRole, X, Y, RotationDegrees,
                 CreatedAt, UpdatedAt, Notes, Color, IsVisible)
            VALUES
                (@SceneGeometryId, @ViewId, @PointIndex, @PointRole, @X, @Y, @RotationDegrees,
                 @CreatedAt, @UpdatedAt, @Notes, @Color, @IsVisible);
            ";

        using var command = new SqliteCommand(sql, connection, transaction);
        AddViewPointParameters(command, point);
        if (command.ExecuteNonQuery() != 1)
        {
            throw new InvalidOperationException("A layout point could not be inserted.");
        }
        using var identity = new SqliteCommand("SELECT last_insert_rowid();", connection, transaction);
        return Convert.ToInt64(identity.ExecuteScalar());
    }
    private static void ValidateItemScene(SqliteConnection connection, SqliteTransaction? transaction, SceneGeometryEntity item)
    {
        if (!item.LayoutSceneId.HasValue)
        {
            return;
        }
        using var command = new SqliteCommand("SELECT LayoutItemId FROM ViewScene WHERE LayoutSceneId = @Scene;", connection, transaction);
        command.Parameters.AddWithValue("@Scene", item.LayoutSceneId.Value);
        object? location = command.ExecuteScalar();
        if (location is null || (item.ViewId != 0 && Convert.ToInt64(location) != item.ViewId))
        {
            throw new InvalidOperationException("The scene must belong to the layout item location.");
        }
        item.ViewId = Convert.ToInt64(location);
    }

    private static void AddSceneGeometryParameters(SqliteCommand command, SceneGeometryEntity item)
    {
        command.Parameters.AddWithValue("@ViewId", item.ViewId);
        command.Parameters.AddWithValue("@LayoutSceneId", (object?)item.LayoutSceneId ?? DBNull.Value);
        command.Parameters.AddWithValue("@ItemName", item.ItemName);
        command.Parameters.AddWithValue("@ItemType", item.ItemType);
        if (!SceneControlSchema.IsGeometry(item.ItemType))
        {
            command.Parameters.AddWithValue("@ControlType", item.ControlType);
        }
        var offset = SceneContainerCoordinates.Offset(command.Connection!, command.Transaction, item.SceneContainerId);
        command.Parameters.AddWithValue("@SceneContainerId", (object?)item.SceneContainerId ?? DBNull.Value);
        command.Parameters.AddWithValue("@X", item.X - offset.X);
        command.Parameters.AddWithValue("@Y", item.Y - offset.Y);
        command.Parameters.AddWithValue("@Z", item.Z);
        command.Parameters.AddWithValue("@Width", item.Width);
        command.Parameters.AddWithValue("@Height", item.Height);
        command.Parameters.AddWithValue("@RotationDegrees", item.RotationDegrees);
        command.Parameters.AddWithValue("@ZIndex", item.ZIndex);
        command.Parameters.AddWithValue("@IsLocked", item.IsLocked ? 1 : 0);
        string? metadataJson = SceneControlSchema.IsGeometry(item.ItemType)
            ? item.MetadataJson
            : SceneControlPropertiesSerializer.Serialize(item.ControlProperties
                ?? throw new InvalidOperationException("A scene control must have typed control properties."));
        command.Parameters.AddWithValue("@MetadataJson", SceneGeometryRepository.ToDbValue(metadataJson));
        command.Parameters.AddWithValue("@MajorItemType", SceneGeometryRepository.ToDbValue(item.MajorItemType));
        command.Parameters.AddWithValue("@CreatedAt", SceneGeometryRepository.ToDbValue(item.CreatedAt));
        command.Parameters.AddWithValue("@UpdatedAt", SceneGeometryRepository.ToDbValue(item.UpdatedAt));
        command.Parameters.AddWithValue("@Notes", SceneGeometryRepository.ToDbValue(item.Notes));
        command.Parameters.AddWithValue("@Color", SceneGeometryRepository.ToDbValue(item.Color));
        command.Parameters.AddWithValue("@IsVisible", SceneGeometryRepository.ToDbValue(item.IsVisible));
        command.Parameters.AddWithValue("@ItemDataJson", SceneGeometryRepository.ToDbValue(item.ItemDataJson));
    }

    internal static void AddViewPointParameters(SqliteCommand command, SceneLayoutPointEntity point)
    {
        command.Parameters.AddWithValue("@SceneGeometryId", point.SceneGeometryId);
        command.Parameters.AddWithValue("@ViewId", point.ViewId);
        command.Parameters.AddWithValue("@PointIndex", point.PointIndex);
        command.Parameters.AddWithValue("@PointRole", SceneGeometryRepository.ToDbValue(point.PointRole));
        var offset = SceneContainerCoordinates.ItemOffset(command.Connection!, command.Transaction, point.SceneGeometryId);
        command.Parameters.AddWithValue("@X", point.X - offset.X);
        command.Parameters.AddWithValue("@Y", point.Y - offset.Y);
        command.Parameters.AddWithValue("@RotationDegrees", SceneGeometryRepository.ToDbValue(point.RotationDegrees));
        command.Parameters.AddWithValue("@CreatedAt", SceneGeometryRepository.ToDbValue(point.CreatedAt));
        command.Parameters.AddWithValue("@UpdatedAt", SceneGeometryRepository.ToDbValue(point.UpdatedAt));
        command.Parameters.AddWithValue("@Notes", SceneGeometryRepository.ToDbValue(point.Notes));
        command.Parameters.AddWithValue("@Color", SceneGeometryRepository.ToDbValue(point.Color));
        command.Parameters.AddWithValue("@IsVisible", SceneGeometryRepository.ToDbValue(point.IsVisible));
    }

}

