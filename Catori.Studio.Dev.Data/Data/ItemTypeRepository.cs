using Catori.Studio.Dev.Data;
using Microsoft.Data.Sqlite;
using System.Collections.ObjectModel;

namespace ViewDesignerTool.Objects.Data
{
    public class ItemTypeRepository
    {
        private readonly string _connectionString;

        public ItemTypeRepository()
        {
            _connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = SqlHelper.GetConnectionString(),
                ForeignKeys = true
            }.ToString();
        }

        public long Insert(ItemTypeEntity layoutItemType)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            const string sql = @"
                INSERT INTO LayoutItemType
                    (ItemTypeCode, ItemTypeName, DisplayOrder, IsActive, CreatedAt)
                VALUES
                    (@ItemTypeCode, @ItemTypeName, @DisplayOrder, @IsActive, @CreatedAt);
                SELECT last_insert_rowid();";

            using var command = new SqliteCommand(sql, connection);
            AddParameters(command, layoutItemType);
            long id = Convert.ToInt64(command.ExecuteScalar());
            layoutItemType.LayoutItemTypeId = id;
            return id;
        }

        public bool Update(ItemTypeEntity layoutItemType)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            const string sql = @"
                UPDATE LayoutItemType
                SET ItemTypeCode = @ItemTypeCode,
                    ItemTypeName = @ItemTypeName,
                    DisplayOrder = @DisplayOrder,
                    IsActive = @IsActive,
                    CreatedAt = @CreatedAt
                WHERE LayoutItemTypeId = @LayoutItemTypeId;";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@LayoutItemTypeId", layoutItemType.LayoutItemTypeId);
            AddParameters(command, layoutItemType);
            return command.ExecuteNonQuery() > 0;
        }

        public bool Upsert(ItemTypeEntity layoutItemType)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            const string sql = @"
                INSERT INTO LayoutItemType
                    (LayoutItemTypeId, ItemTypeCode, ItemTypeName, DisplayOrder, IsActive, CreatedAt)
                VALUES
                    (@LayoutItemTypeId, @ItemTypeCode, @ItemTypeName, @DisplayOrder, @IsActive, @CreatedAt)
                ON CONFLICT(LayoutItemTypeId) DO UPDATE SET
                    ItemTypeCode = excluded.ItemTypeCode,
                    ItemTypeName = excluded.ItemTypeName,
                    DisplayOrder = excluded.DisplayOrder,
                    IsActive = excluded.IsActive,
                    CreatedAt = excluded.CreatedAt;";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@LayoutItemTypeId", layoutItemType.LayoutItemTypeId);
            AddParameters(command, layoutItemType);
            return command.ExecuteNonQuery() > 0;
        }

        public bool Delete(long layoutItemTypeId)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "DELETE FROM LayoutItemType WHERE LayoutItemTypeId = @LayoutItemTypeId;",
                connection);
            command.Parameters.AddWithValue("@LayoutItemTypeId", layoutItemTypeId);
            return command.ExecuteNonQuery() > 0;
        }

        public ItemTypeEntity? Get(long layoutItemTypeId)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "SELECT * FROM LayoutItemType WHERE LayoutItemTypeId = @LayoutItemTypeId;",
                connection);
            command.Parameters.AddWithValue("@LayoutItemTypeId", layoutItemTypeId);

            using var reader = command.ExecuteReader();
            return reader.Read() ? ReadLayoutItemType(reader) : null;
        }

        public List<ItemTypeEntity> GetAll()
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(
                "SELECT * FROM LayoutItemType ORDER BY DisplayOrder, ItemTypeName, LayoutItemTypeId;",
                connection);
            using var reader = command.ExecuteReader();

            var layoutItemTypes = new List<ItemTypeEntity>();
            while (reader.Read())
                layoutItemTypes.Add(ReadLayoutItemType(reader));

            return layoutItemTypes;
        }

    
        private static void AddParameters(SqliteCommand command, ItemTypeEntity layoutItemType)
        {
            command.Parameters.AddWithValue("@ItemTypeCode", layoutItemType.ItemTypeCode);
            command.Parameters.AddWithValue("@ItemTypeName", layoutItemType.ItemTypeName);
            command.Parameters.AddWithValue("@DisplayOrder", layoutItemType.DisplayOrder);
            command.Parameters.AddWithValue("@IsActive", layoutItemType.IsActive ? 1 : 0);
            command.Parameters.AddWithValue("@CreatedAt", layoutItemType.CreatedAt);
        }

        private static ItemTypeEntity ReadLayoutItemType(SqliteDataReader reader)
            => new()
            {
                LayoutItemTypeId = reader.GetInt64(reader.GetOrdinal("LayoutItemTypeId")),
                ItemTypeCode = reader.GetString(reader.GetOrdinal("ItemTypeCode")),
                ItemTypeName = reader.GetString(reader.GetOrdinal("ItemTypeName")),
                DisplayOrder = reader.GetInt64(reader.GetOrdinal("DisplayOrder")),
                IsActive = reader.GetInt64(reader.GetOrdinal("IsActive")) != 0,
                CreatedAt = reader.GetString(reader.GetOrdinal("CreatedAt"))
            };

        public void SaveAll(ObservableCollection<ItemTypeEntity> layoutItemTypes)
        {
            foreach (var item in layoutItemTypes)
            {
                if (item.LayoutItemTypeId == 0)
                    Insert(item);
                else
                    Update(item);
            }
        }
    }
}
