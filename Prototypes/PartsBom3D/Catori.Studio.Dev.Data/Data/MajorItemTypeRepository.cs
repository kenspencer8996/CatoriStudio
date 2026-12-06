using Catori.Studio.Dev.Data;
using Microsoft.Data.Sqlite;
using System.Collections.ObjectModel;

namespace ViewDesignerTool.Objects.Data
{
    public class MajorItemTypeRepository
    {
        private readonly string _connectionString;

        public MajorItemTypeRepository()
        {
            _connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = SqlHelper.GetDatabasePath(),
                ForeignKeys = true
            }.ToString();
        }

        public long Insert(MajorItemTypeEntity layoutMajorItemType)
        {
            long id;
            try
            {
                using var connection = SqlHelper.GetConnection();
                connection.Open();

                const string sql = @"
                INSERT INTO LayoutMajorItemType
                    (ItemTypeCode, ItemTypeName, DisplayOrder, IsActive, CreatedAt)
                VALUES
                    (@ItemTypeCode, @ItemTypeName, @DisplayOrder, @IsActive, @CreatedAt);
                SELECT last_insert_rowid();";

                using var command = new SqliteCommand(sql, connection);
                AddParameters(command, layoutMajorItemType);
                id = Convert.ToInt64(command.ExecuteScalar());
                layoutMajorItemType.LayoutMajorItemTypeId = id;
            }
            catch (Exception ex)
            {
                throw;
            }
            return id;
        }

        public bool Update(MajorItemTypeEntity layoutMajorItemType)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            const string sql = @"
                UPDATE LayoutMajorItemType
                SET ItemTypeCode = @ItemTypeCode,
                    ItemTypeName = @ItemTypeName,
                    DisplayOrder = @DisplayOrder,
                    IsActive = @IsActive,
                    CreatedAt = @CreatedAt
                WHERE LayoutMajorItemTypeId = @LayoutMajorItemTypeId;";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@LayoutMajorItemTypeId", layoutMajorItemType.LayoutMajorItemTypeId);
            AddParameters(command, layoutMajorItemType);
            return command.ExecuteNonQuery() > 0;
        }

        public bool Upsert(MajorItemTypeEntity layoutMajorItemType)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            const string sql = @"
                INSERT INTO LayoutMajorItemType
                    (LayoutMajorItemTypeId, ItemTypeCode, ItemTypeName, DisplayOrder, IsActive, CreatedAt)
                VALUES
                    (@LayoutMajorItemTypeId, @ItemTypeCode, @ItemTypeName, @DisplayOrder, @IsActive, @CreatedAt)
                ON CONFLICT(LayoutMajorItemTypeId) DO UPDATE SET
                    ItemTypeCode = excluded.ItemTypeCode,
                    ItemTypeName = excluded.ItemTypeName,
                    DisplayOrder = excluded.DisplayOrder,
                    IsActive = excluded.IsActive,
                    CreatedAt = excluded.CreatedAt;";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@LayoutMajorItemTypeId", layoutMajorItemType.LayoutMajorItemTypeId);
            AddParameters(command, layoutMajorItemType);
            return command.ExecuteNonQuery() > 0;
        }

        public bool Delete(long layoutMajorItemTypeId)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "DELETE FROM LayoutMajorItemType WHERE LayoutMajorItemTypeId = @LayoutMajorItemTypeId;",
                connection);
            command.Parameters.AddWithValue("@LayoutMajorItemTypeId", layoutMajorItemTypeId);
            return command.ExecuteNonQuery() > 0;
        }

        public MajorItemTypeEntity? Get(long layoutMajorItemTypeId)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "SELECT * FROM LayoutMajorItemType WHERE LayoutMajorItemTypeId = @LayoutMajorItemTypeId;",
                connection);
            command.Parameters.AddWithValue("@LayoutMajorItemTypeId", layoutMajorItemTypeId);

            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadLayoutMajorItemType(reader) : null;
        }

        public List<MajorItemTypeEntity> GetAll()
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "SELECT * FROM LayoutMajorItemType ORDER BY DisplayOrder, ItemTypeName, LayoutMajorItemTypeId;",
                connection);
            using var reader = command.ExecuteReader();

            var layoutMajorItemTypes = new List<MajorItemTypeEntity>();
            while (reader.Read())
                layoutMajorItemTypes.Add(ReadLayoutMajorItemType(reader));

            return layoutMajorItemTypes;
        }

    
        private static void AddParameters(SqliteCommand command, MajorItemTypeEntity layoutMajorItemType)
        {
            command.Parameters.AddWithValue("@ItemTypeCode", layoutMajorItemType.ItemTypeCode);
            command.Parameters.AddWithValue("@ItemTypeName", layoutMajorItemType.ItemTypeName);
            command.Parameters.AddWithValue("@DisplayOrder", layoutMajorItemType.DisplayOrder);
            command.Parameters.AddWithValue("@IsActive", layoutMajorItemType.IsActive ? 1 : 0);
            command.Parameters.AddWithValue("@CreatedAt", layoutMajorItemType.CreatedAt);
        }

        private static MajorItemTypeEntity ReadLayoutMajorItemType(SqliteDataReader reader)
            => new()
            {
                LayoutMajorItemTypeId = reader.GetInt64(reader.GetOrdinal("LayoutMajorItemTypeId")),
                ItemTypeCode = reader.GetString(reader.GetOrdinal("ItemTypeCode")),
                ItemTypeName = reader.GetString(reader.GetOrdinal("ItemTypeName")),
                DisplayOrder = reader.GetInt64(reader.GetOrdinal("DisplayOrder")),
                IsActive = reader.GetInt64(reader.GetOrdinal("IsActive")) != 0,
                CreatedAt = reader.GetString(reader.GetOrdinal("CreatedAt"))
            };

        public void SaveAll(ObservableCollection<MajorItemTypeEntity> majorItemTypes)
        {
            foreach (var item in majorItemTypes)
            {
                if (item.LayoutMajorItemTypeId == 0)
                    Insert(item);
                else
                    Update(item);
            }
        }
    }
}
