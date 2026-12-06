using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.Data;
using Microsoft.Data.Sqlite;

namespace ViewDesignerTool.Objects.Data
{
    public class ViewRepository
    {
        private readonly string _connectionString;
        private const string ViewSelect = "SELECT l.*, COALESCE((SELECT ImagePath FROM ViewScene WHERE LayoutItemId=l.ViewId ORDER BY COALESCE(Ordinal,0), LayoutSceneId LIMIT 1), '') AS SceneImagePath FROM View l";

        public ViewRepository()
        {
            _connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = SqlHelper.GetConnectionString(),
                ForeignKeys = true
            }.ToString();
            EnsureViewTypeColumn();
            _ = new ViewSceneRepository();
        }

        public void Insert(ViewEntity location)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();
            string sql = @"
                INSERT INTO View
                    (ViewName, ViewType, WorldType, WorldPathsJson, CreatedAt, Description, LaunchButtonImagePath, LaunchButtonTransparent, CreateStartupButton, AutoBuildAndRun)
                VALUES
                    (@ViewName, @ViewType, @WorldType, @WorldPathsJson, @CreatedAt, @Description, @LaunchButtonImagePath, @LaunchButtonTransparent, @CreateStartupButton, @AutoBuildAndRun);
                SELECT last_insert_rowid();";

            using var command = new SqliteCommand(sql, connection);
            AddParameters(command, location);
            // execute scalar returns last_insert_rowid
            var id = command.ExecuteScalar();
            if (id != null && long.TryParse(id.ToString(), out var insertedId))
                location.ViewId = insertedId;
        }

        public void Update(ViewEntity location)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            string sql = @"
                UPDATE View
                SET ViewName = @ViewName,
                    ViewType = @ViewType,
                    WorldType = @WorldType,
                    WorldPathsJson = @WorldPathsJson,
                    CreatedAt = @CreatedAt,
                    Description = @Description,
                    LaunchButtonImagePath = @LaunchButtonImagePath,
                    LaunchButtonTransparent = @LaunchButtonTransparent,
                    CreateStartupButton = @CreateStartupButton,
                    AutoBuildAndRun = @AutoBuildAndRun
                WHERE ViewId = @ViewId;";

            using var command = new SqliteCommand(sql, connection);
            command.Parameters.AddWithValue("@ViewId", location.ViewId);
            AddParameters(command, location);
            command.ExecuteNonQuery();

        }

        public void Upsert(ViewEntity location)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            string sql = @"
                INSERT INTO View
                    (ViewId, ViewName, ViewType, WorldType, WorldPathsJson, CreatedAt, Description, LaunchButtonImagePath, LaunchButtonTransparent, CreateStartupButton, AutoBuildAndRun)
                VALUES
                    (@ViewId, @ViewName, @ViewType, @WorldType, @WorldPathsJson, @CreatedAt, @Description, @LaunchButtonImagePath, @LaunchButtonTransparent, @CreateStartupButton, @AutoBuildAndRun)
                ON CONFLICT(ViewId) DO UPDATE SET
                    ViewName = excluded.ViewName,
                    ViewType = excluded.ViewType,
                    WorldType = excluded.WorldType,
                    WorldPathsJson = excluded.WorldPathsJson,
                    CreatedAt = excluded.CreatedAt,
                    Description = excluded.Description,
                    LaunchButtonImagePath = excluded.LaunchButtonImagePath,
                    LaunchButtonTransparent = excluded.LaunchButtonTransparent,
                    CreateStartupButton = excluded.CreateStartupButton,
                    AutoBuildAndRun = excluded.AutoBuildAndRun;";

            using var command = new SqliteCommand(sql, connection);
            // include ViewId for upsert (0 or existing id)
            command.Parameters.AddWithValue("@ViewId", location.ViewId);
            AddParameters(command, location);
            command.ExecuteNonQuery();

        }

        public bool Delete(long locationId)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand("DELETE FROM View WHERE ViewId = @ViewId;", connection);
            command.Parameters.AddWithValue("@ViewId", locationId);
            return command.ExecuteNonQuery() > 0;
        }

        public ViewEntity? Get(long locationId)
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(ViewSelect + " WHERE l.ViewId = @ViewId;", connection);
            command.Parameters.AddWithValue("@ViewId", locationId);

            using var reader = command.ExecuteReader();
            var entity = reader.Read() ? ReadView(reader) : null;
            reader.Close();
            if (entity?.WorldType == ViewWorldType.ThreeDimensional)
            {
                entity.WorldModels = new Catori.Studio.Dev.Data.Data.ViewWorldModelRepository().GetForView(locationId);
            }
            return entity;
        }

    

        public List<ViewEntity> GetAll()
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();

            using var command = new SqliteCommand(ViewSelect + " ORDER BY l.ViewName, l.ViewId;", connection);
            using var reader = command.ExecuteReader();

            var locations = new List<ViewEntity>();
            while (reader.Read())
                locations.Add(ReadView(reader));

            return locations;
        }

           private static void AddParameters(SqliteCommand command, ViewEntity location)
        {
            command.Parameters.AddWithValue("@ViewName", location.ViewName);
            command.Parameters.AddWithValue("@ViewType", location.ViewType);
            command.Parameters.AddWithValue("@WorldType", (int)location.WorldType);
            command.Parameters.AddWithValue("@WorldPathsJson", location.WorldPathsJson);
            command.Parameters.AddWithValue("@CreatedAt", location.CreatedAt);
            command.Parameters.AddWithValue("@Description", SceneGeometryRepository.ToDbValue(location.Description));
            command.Parameters.AddWithValue("@LaunchButtonImagePath", SceneGeometryRepository.ToDbValue(location.LaunchButtonImagePath));
            command.Parameters.AddWithValue("@LaunchButtonTransparent", location.LaunchButtonTransparent ? 1 : 0);
            command.Parameters.AddWithValue("@CreateStartupButton", location.CreateStartupButton ? 1 : 0);
            command.Parameters.AddWithValue("@AutoBuildAndRun", location.AutoBuildAndRun ? 1 : 0);
        }


        private static ViewEntity ReadView(SqliteDataReader reader)
        {
            var entity = new ViewEntity();
            entity.WorldPathsJson = reader.GetString(reader.GetOrdinal("WorldPathsJson"));
            entity.WorldType = (ViewWorldType)reader.GetInt32(reader.GetOrdinal("WorldType"));
            int ord;

            ord = reader.GetOrdinal("ViewId");
            entity.ViewId = reader.IsDBNull(ord) ? 0 : reader.GetInt64(ord);

            ord = reader.GetOrdinal("ViewName");
            entity.ViewName = reader.IsDBNull(ord) ? string.Empty : reader.GetString(ord);

            ord = reader.GetOrdinal("ViewType");
            entity.ViewType = reader.IsDBNull(ord) ? string.Empty : reader.GetString(ord);

            ord = reader.GetOrdinal("CreatedAt");
            entity.CreatedAt = reader.IsDBNull(ord) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") : reader.GetString(ord);

            ord = reader.GetOrdinal("Description");
            entity.Description = reader.IsDBNull(ord) ? null : reader.GetString(ord);

            ord = reader.GetOrdinal("LaunchButtonImagePath");
            entity.LaunchButtonImagePath = reader.IsDBNull(ord) ? string.Empty : reader.GetString(ord);

            ord = reader.GetOrdinal("LaunchButtonTransparent");
            entity.LaunchButtonTransparent = reader.IsDBNull(ord) ? true : reader.GetInt32(ord) != 0;

            ord = reader.GetOrdinal("CreateStartupButton");
            entity.CreateStartupButton = reader.IsDBNull(ord) ? false : reader.GetInt32(ord) != 0;

            ord = reader.GetOrdinal("AutoBuildAndRun");
            entity.AutoBuildAndRun = reader.IsDBNull(ord) ? false : reader.GetInt32(ord) != 0;

            return entity;
        }

        private void EnsureViewTypeColumn()
        {
            using var connection = SqlHelper.GetConnection();
            connection.Open();
            using var tableCommand = new SqliteCommand(
                "SELECT 1 FROM sqlite_schema WHERE type = 'table' AND name = 'View' LIMIT 1;",
                connection
            );
            if (tableCommand.ExecuteScalar() == null)
            {
                return;
            }
            Catori.Studio.Dev.Data.Data.ViewWorldSchema.Ensure(connection);
            EnsureColumn(connection,"ViewType","TEXT NOT NULL DEFAULT ''");
            EnsureColumn(connection,"LaunchButtonImagePath","TEXT NULL");
            EnsureColumn(connection,"LaunchButtonTransparent","INTEGER NOT NULL DEFAULT 1");
            EnsureColumn(connection,"CreateStartupButton","INTEGER NOT NULL DEFAULT 0");
            EnsureColumn(connection,"AutoBuildAndRun","INTEGER NOT NULL DEFAULT 0");
        }
        private static void EnsureColumn(SqliteConnection connection,string name,string definition)
        {
            using var check=new SqliteCommand($"SELECT 1 FROM pragma_table_info('View') WHERE name = '{name}' LIMIT 1;",connection);
            if(check.ExecuteScalar()!=null)return;
            using var add=new SqliteCommand($"ALTER TABLE View ADD COLUMN {name} {definition};",connection);add.ExecuteNonQuery();
        }
    }
}
