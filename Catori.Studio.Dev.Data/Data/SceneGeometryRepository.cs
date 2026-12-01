using Catori.Studio.Dev.Data;
using Microsoft.Data.Sqlite;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;

namespace ViewDesignerTool.Objects.Data
{
    public class SceneGeometryRepository
    {
        private readonly string _connectionString;
        public string DatabasePath { get; }
        private readonly bool _hasLegacyViewId;
        private readonly string ItemSelect = "SELECT i.*, COALESCE(json_extract(p.LocationJSON,'$.X'),0) AS ContainerX, COALESCE(json_extract(p.LocationJSON,'$.Y'),0) AS ContainerY, c.ControlType AS StoredControlType, COALESCE(s.LayoutItemId, 0) AS DerivedViewId FROM SceneItemView i LEFT JOIN ViewScene s ON s.LayoutSceneId = i.LayoutSceneId LEFT JOIN SceneControl c ON c.SceneControlId = i.SceneGeometryId LEFT JOIN SceneContainer p ON p.SceneContainerId=i.SceneContainerId ";

       

        public SceneGeometryRepository(string? databasePath = null)
        {
            DatabasePath = databasePath ?? SqlHelper.GetDatabasePath();
            _connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = DatabasePath,
                ForeignKeys = true
            }.ToString();

            if (databasePath is null)
            {
                SceneGeometrySchema.Ensure();
                EnsureItemDataJsonColumn();
                _ = new ViewSceneRepository();
                RetireLayoutTypeLookupTables();
            }
            SceneControlSchema.Require(_connectionString);
            Catori.Studio.Dev.Data.Data.SceneContainerSchema.Ensure(_connectionString);
            using (var containerSchemaConnection = new SqliteConnection(_connectionString))
            {
                containerSchemaConnection.Open();
                ItemSelect = ItemSelect.Replace("p.LocationJSON", "p." + Catori.Studio.Dev.Data.Data.SceneContainerSchema.LocationColumn(containerSchemaConnection));
            }
            using var schemaConnection = OpenConnection();
            schemaConnection.Open();
            using var schemaCommand = new SqliteCommand("SELECT count(*) FROM pragma_table_info('SceneGeometry') WHERE name = 'ViewId';", schemaConnection);
            _hasLegacyViewId = Convert.ToInt64(schemaCommand.ExecuteScalar()) != 0;
        }

        private SqliteConnection OpenConnection()
        {
            return new SqliteConnection(_connectionString);
        }

        private void RetireLayoutTypeLookupTables()
        {
            using var connection = OpenConnection();
            connection.Open();
            using var command = new SqliteCommand(@"
                DROP TABLE IF EXISTS LayoutItemType;
                DROP TABLE IF EXISTS LayoutMajorItemType;", connection);
            command.ExecuteNonQuery();
        }

        private void EnsureItemDataJsonColumn()
        {
            using var connection = OpenConnection();
            connection.Open();

            using var tableCommand = new SqliteCommand(
                "SELECT 1 FROM sqlite_schema WHERE type = 'table' AND name = 'SceneGeometry' LIMIT 1;",
                connection);
            if (tableCommand.ExecuteScalar() == null)
                return;

            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var columnCommand = new SqliteCommand("PRAGMA table_info(SceneGeometry);", connection))
            using (var reader = columnCommand.ExecuteReader())
            {
                while (reader.Read())
                    columns.Add(reader.GetString(reader.GetOrdinal("name")));
            }

            if (columns.Contains("ItemDataJson"))
                return;

            string sql = columns.Contains("WPFPath")
                ? "ALTER TABLE SceneGeometry RENAME COLUMN WPFPath TO ItemDataJson;"
                : "ALTER TABLE SceneGeometry ADD COLUMN ItemDataJson TEXT NULL;";

            using var migrationCommand = new SqliteCommand(sql, connection);
            migrationCommand.ExecuteNonQuery();
        }

        public long InsertSceneGeometry(SceneGeometryEntity item)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            long previousId = item.SceneGeometryId;
            try
            {
                long id = SceneGeometryWriter.InsertSceneGeometry(connection, transaction, item, _hasLegacyViewId);
                transaction.Commit();
                return id;
            }
            catch
            {
                item.SceneGeometryId = previousId;
                throw;
            }
        }
        public void UpdateViewLayouts(ObservableCollection<SceneGeometryEntity> geometry)
        {
            foreach (var entity in geometry)
            {
                if (entity.SceneGeometryId == 0)
                    InsertSceneGeometry(entity);
                else
                    UpdateSceneGeometry(entity);
            }
        }
        public bool UpdateSceneGeometry(SceneGeometryEntity item)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            bool updated = SceneGeometryWriter.UpdateSceneGeometry(connection, transaction, item, _hasLegacyViewId);
            transaction.Commit();
            return updated;
        }
        public bool DeleteSceneGeometry(long sceneGeometryId)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();

            using (var assignmentCommand = new SqliteCommand(
                "DELETE FROM ViewProductionAssetPart WHERE location_layout_item_id = @SceneGeometryId;",
                connection, transaction))
            {
                assignmentCommand.Parameters.AddWithValue("@SceneGeometryId", sceneGeometryId);
                assignmentCommand.ExecuteNonQuery();
            }

            using var command = new SqliteCommand(
                "DELETE FROM SceneItem WHERE SceneItemId = @SceneGeometryId;",
                connection, transaction);
            command.Parameters.AddWithValue("@SceneGeometryId", sceneGeometryId);
            bool deleted = command.ExecuteNonQuery() > 0;
            transaction.Commit();
            return deleted;
        }

        public SceneGeometryEntity? GetSceneGeometry(long sceneGeometryId)
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                ItemSelect + "WHERE i.SceneGeometryId = @SceneGeometryId;",
                connection);
            command.Parameters.AddWithValue("@SceneGeometryId", sceneGeometryId);

            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadSceneGeometry(reader) : null;
        }

        public SceneGeometryEntity? GetSceneGeometry(long locationId, string itemName, long? sceneId = null)
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                ItemSelect + @"WHERE s.LayoutItemId = @ViewId
                    AND i.ItemName = @ItemName COLLATE BINARY
                    AND (@SceneId IS NULL OR i.LayoutSceneId = @SceneId)
                  ORDER BY i.SceneGeometryId LIMIT 2;",
                connection);
            command.Parameters.AddWithValue("@ViewId", locationId);
            command.Parameters.AddWithValue("@ItemName", itemName);
            command.Parameters.AddWithValue("@SceneId", (object?)sceneId ?? DBNull.Value);

            using var reader = command.ExecuteReader();
            var item = reader.Read() ? ReadSceneGeometry(reader) : null;
            if (reader.Read())
            {
                throw new InvalidOperationException("More than one item has this name. Select its scene.");
            }
            return item;
        }

        public List<SceneGeometryEntity> GetSceneGeometrys(long locationId, long? layoutSceneId = null)
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                ItemSelect + "WHERE s.LayoutItemId = @ViewId AND (@LayoutSceneId IS NULL OR i.LayoutSceneId = @LayoutSceneId) ORDER BY COALESCE(s.Ordinal, 0), s.LayoutSceneId, i.ZIndex, i.SceneGeometryId;",
                connection);
            command.Parameters.AddWithValue("@ViewId", locationId);
            command.Parameters.AddWithValue("@LayoutSceneId", (object?)layoutSceneId ?? DBNull.Value);

            using var reader = command.ExecuteReader();
            var items = new List<SceneGeometryEntity>();
            while (reader.Read())
            {
                SceneGeometryEntity item = ReadSceneGeometry(reader);
                item.CurrentPoints = GetPointsBySceneGeometryId(item.SceneGeometryId);
                item.RobotPoses = GetRobotPoses(item.SceneGeometryId);
                items.Add(item);
             }
            return items;
        }

        public List<SceneGeometryEntity> GetAllSceneGeometrys()
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                ItemSelect + "ORDER BY DerivedViewId, COALESCE(s.Ordinal, 0), s.LayoutSceneId, i.ZIndex, i.SceneGeometryId;",
                connection);

            using var reader = command.ExecuteReader();
            var items = new List<SceneGeometryEntity>();
            while (reader.Read())
            {
                SceneGeometryEntity item = ReadSceneGeometry(reader);
                item.CurrentPoints = GetPointsBySceneGeometryId(item.SceneGeometryId);
                item.RobotPoses = GetRobotPoses(item.SceneGeometryId);
                items.Add(item);
            }
            return items;
        }

        public string? GetViewName(long locationId)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var command = new SqliteCommand(
                "SELECT ViewName FROM View WHERE ViewId = @ViewId;", connection);
            command.Parameters.AddWithValue("@ViewId", locationId);
            return command.ExecuteScalar() as string;
        }

        public long? GetViewIdByName(string locationName)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var command = new SqliteCommand(
                "SELECT ViewId FROM View WHERE ViewName = @ViewName COLLATE NOCASE LIMIT 1;", connection);
            command.Parameters.AddWithValue("@ViewName", locationName);
            var value = command.ExecuteScalar();
            return value == null || value == DBNull.Value ? null : Convert.ToInt64(value);
        }

        public bool DeleteViewPoint(long sceneGeometryId, long pointIndex)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var command = new SqliteCommand(
                "DELETE FROM ViewPoint WHERE SceneGeometryId = @ItemId AND PointIndex = @PointIndex;", connection);
            command.Parameters.AddWithValue("@ItemId", sceneGeometryId);
            command.Parameters.AddWithValue("@PointIndex", pointIndex);
            return command.ExecuteNonQuery() > 0;
        }

        public long InsertViewPoint(SceneLayoutPointEntity point)
        {
            using var connection = OpenConnection();
            connection.Open();
            point.ViewLayoutPointId = SceneGeometryWriter.InsertViewPoint(connection, null, point);
            return point.ViewLayoutPointId;
        }
        public bool UpdateViewPoint(SceneLayoutPointEntity point)
        {
            using var connection = OpenConnection();
            connection.Open();

            const string sql = @"
                UPDATE ViewPoint
                SET SceneGeometryId = @SceneGeometryId,
                    ViewId = @ViewId,
                    PointIndex = @PointIndex,
                    PointRole = @PointRole,
                    X = @X,
                    Y = @Y,
                    RotationDegrees = @RotationDegrees,
                    CreatedAt = @CreatedAt,
                    UpdatedAt = @UpdatedAt,
                    Notes = @Notes,
                    Color = @Color,
                    IsVisible = @IsVisible
                WHERE ViewLayoutPointId = @ViewLayoutPointId;";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@ViewLayoutPointId", point.ViewLayoutPointId);
            SceneGeometryWriter.AddViewPointParameters(command, point);
            return command.ExecuteNonQuery() > 0;
        }

        public bool DeleteViewPoint(long locationLayoutPointId)
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "DELETE FROM ViewPoint WHERE ViewLayoutPointId = @ViewLayoutPointId;",
                connection);
            command.Parameters.AddWithValue("@ViewLayoutPointId", locationLayoutPointId);
            return command.ExecuteNonQuery() > 0;
        }
        private List<SceneLayoutPointEntity> GetPointsBySceneGeometryId(long sceneGeometryId)
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "SELECT * FROM ViewPoint WHERE SceneGeometryId = @sceneGeometryId ORDER BY PointIndex;",
                connection);
            command.Parameters.AddWithValue("@sceneGeometryId", sceneGeometryId);

            using var reader = command.ExecuteReader();
            var points = new List<SceneLayoutPointEntity>();
            while (reader.Read())
                points.Add(ReadViewPoint(reader));

            var offset = SceneContainerCoordinates.ItemOffset(connection, null, sceneGeometryId);
            foreach (var point in points)
            {
                point.X += offset.X;
                point.Y += offset.Y;
            }
            return points;
        }

        public int CountSceneGeometrys(long locationId)
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "SELECT COUNT(*) FROM SceneItemView WHERE LayoutSceneId IN (SELECT LayoutSceneId FROM ViewScene WHERE LayoutItemId = @ViewId);",
                connection);
            command.Parameters.AddWithValue("@ViewId", locationId);
            return Convert.ToInt32(command.ExecuteScalar());
        }

        public List<RobotPoseEntity> GetRobotPoses(long sceneGeometryId)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var command = new SqliteCommand(
                "SELECT ItemDataJson FROM SceneItemView WHERE SceneGeometryId = @SceneGeometryId;", connection);
            command.Parameters.AddWithValue("@SceneGeometryId", sceneGeometryId);
            var json = command.ExecuteScalar() as string;
            var poses = new List<RobotPoseEntity>();
            if (string.IsNullOrWhiteSpace(json))
                return poses;
            try
            {
                var stored = JsonSerializer.Deserialize<List<StoredRobotPose>>(json) ?? new();
                for (var index = 0; index < stored.Count; index++)
                {
                    poses.Add(new RobotPoseEntity
                    {
                        RobotPoseId = index + 1,
                        SceneGeometryId = sceneGeometryId,
                        PoseName = stored[index].PoseName,
                        Pose = stored[index].Angles.GetRawText()
                    });
                }
            }
            catch (JsonException) { }
            return poses;
        }

        public void ReplaceRobotPoses(long sceneGeometryId, IEnumerable<RobotPoseEntity> poses)
        {
            using var connection = OpenConnection();
            connection.Open();
            var stored = new List<StoredRobotPose>();
            var index = 1L;
            foreach (var pose in poses)
            {
                pose.SceneGeometryId = sceneGeometryId;
                pose.RobotPoseId = index++;
                using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(pose.Pose) ? "[]" : pose.Pose);
                stored.Add(new StoredRobotPose { PoseName = pose.PoseName, Angles = document.RootElement.Clone() });
            }
            using var update = new SqliteCommand(
                "UPDATE SceneControl SET ItemDataJson = @ItemDataJson WHERE SceneControlId = @SceneGeometryId;", connection);
            update.Parameters.AddWithValue("@SceneGeometryId", sceneGeometryId);
            update.Parameters.AddWithValue("@ItemDataJson", JsonSerializer.Serialize(stored));
            update.ExecuteNonQuery();
        }

        private sealed class StoredRobotPose
        {
            public string PoseName { get; set; } = string.Empty;
            public JsonElement Angles { get; set; }
        }

        public void DeleteViewPointByLayoutId(long SceneGeometryId)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var command = new SqliteCommand(
                "DELETE FROM ViewPoint WHERE SceneGeometryId = @SceneGeometryId;",
                connection);
            command.Parameters.AddWithValue("@SceneGeometryId", SceneGeometryId);
            command.ExecuteNonQuery();
        }
        public int CountViewPoints(long locationId)
        {
            using var connection = OpenConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "SELECT COUNT(*) FROM ViewPoint WHERE ViewId = @ViewId;",
                connection);
            command.Parameters.AddWithValue("@ViewId", locationId);
            return Convert.ToInt32(command.ExecuteScalar());
        }

        public void DeleteViewLayoutByViewId(long locationId)
        {
            using var connection = OpenConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();

            using (var pointCommand = new SqliteCommand(
                "DELETE FROM ViewPoint WHERE ViewId = @ViewId;",
                connection,
                transaction))
            {
                pointCommand.Parameters.AddWithValue("@ViewId", locationId);
                pointCommand.ExecuteNonQuery();
            }

            using (var itemCommand = new SqliteCommand(
                "DELETE FROM SceneItem WHERE SceneItemId IN (SELECT SceneGeometryId FROM SceneItemView WHERE LayoutSceneId IN (SELECT LayoutSceneId FROM ViewScene WHERE LayoutItemId = @ViewId));",
                connection,
                transaction))
            {
                itemCommand.Parameters.AddWithValue("@ViewId", locationId);
                itemCommand.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        private static SceneGeometryEntity ReadSceneGeometry(SqliteDataReader reader)
            => new()
            {
                SceneGeometryId = reader.GetInt64(reader.GetOrdinal("SceneGeometryId")),
                ViewId = reader.GetInt64(reader.GetOrdinal("DerivedViewId")),
                LayoutSceneId = reader.IsDBNull(reader.GetOrdinal("LayoutSceneId")) ? null : reader.GetInt64(reader.GetOrdinal("LayoutSceneId")),
                ItemName = reader.GetString(reader.GetOrdinal("ItemName")),
                ControlType = GetNullableString(reader, "StoredControlType") ?? string.Empty,
                ItemType = reader.GetString(reader.GetOrdinal("ItemType")),
                SceneContainerId = reader.IsDBNull(reader.GetOrdinal("SceneContainerId")) ? null : reader.GetInt64(reader.GetOrdinal("SceneContainerId")),
                X = reader.GetDouble(reader.GetOrdinal("X")) + reader.GetDouble(reader.GetOrdinal("ContainerX")),
                Y = reader.GetDouble(reader.GetOrdinal("Y")) + reader.GetDouble(reader.GetOrdinal("ContainerY")),
                Z = reader.GetDouble(reader.GetOrdinal("Z")),
                Width = reader.GetDouble(reader.GetOrdinal("Width")),
                Height = reader.GetDouble(reader.GetOrdinal("Height")),
                RotationDegrees = reader.GetDouble(reader.GetOrdinal("RotationDegrees")),
                ZIndex = reader.GetInt64(reader.GetOrdinal("ZIndex")),
                IsLocked = reader.GetInt64(reader.GetOrdinal("IsLocked")) != 0,
                MetadataJson = SceneControlSchema.IsGeometry(reader.GetString(reader.GetOrdinal("ItemType")))
                    ? SceneItemMetadata.Normalize(GetNullableString(reader, "MetadataJson"))
                    : GetNullableString(reader, "MetadataJson"),
                MajorItemType = GetNullableString(reader, "MajorItemType"),
                CreatedAt = GetNullableString(reader, "CreatedAt"),
                UpdatedAt = GetNullableString(reader, "UpdatedAt"),
                Notes = GetNullableString(reader, "Notes"),
                Color = GetNullableString(reader, "Color"),
                IsVisible = GetNullableBool(reader, "IsVisible"),
                ItemDataJson = GetNullableString(reader, "ItemDataJson")
            };

        private static SceneLayoutPointEntity ReadViewPoint(SqliteDataReader reader)
            => new()
            {
                ViewLayoutPointId = reader.GetInt64(reader.GetOrdinal("ViewLayoutPointId")),
                SceneGeometryId = reader.GetInt64(reader.GetOrdinal("SceneGeometryId")),
                ViewId = reader.GetInt64(reader.GetOrdinal("ViewId")),
                PointIndex = reader.GetInt64(reader.GetOrdinal("PointIndex")),
                PointRole = GetNullableString(reader, "PointRole"),
                X = reader.GetDouble(reader.GetOrdinal("X")),
                Y = reader.GetDouble(reader.GetOrdinal("Y")),
                RotationDegrees = GetNullableDouble(reader, "RotationDegrees"),
                CreatedAt = GetNullableString(reader, "CreatedAt"),
                UpdatedAt = GetNullableString(reader, "UpdatedAt"),
                Notes = GetNullableString(reader, "Notes"),
                Color = GetNullableString(reader, "Color"),
                IsVisible = GetNullableBool(reader, "IsVisible")
            };

       

        internal static object ToDbValue(string? value)
            => string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;

        internal static object ToDbValue(double? value)
            => value.HasValue ? value.Value : DBNull.Value;

        internal static object ToDbValue(bool? value)
            => value.HasValue ? value.Value ? 1 : 0 : DBNull.Value;

        internal static string? GetNullableString(SqliteDataReader reader, string columnName)
        {
            int ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        internal static double? GetNullableDouble(SqliteDataReader reader, string columnName)
        {
            int ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetDouble(ordinal);
        }

        internal static bool? GetNullableBool(SqliteDataReader reader, string columnName)
        {
            int ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal) != 0;
        }
    }

}


