using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public sealed class PathProductionSettings
{
    public long SourceLayoutItemId { get; set; }
    public long? TargetLayoutItemId { get; set; }
    public long? TargetControlId { get; set; }
    public string Action { get; set; } = "None";
    public double DurationSeconds { get; set; } = 2;
    public double? ControlWidth { get; set; }
    public double? ControlHeight { get; set; }
    public bool RotateWithPath { get; set; } = true;
    public bool AutoReverse { get; set; }
    public bool IsDeferred { get; set; }
    public double SpeedRatio { get; set; } = 1;
    public double AccelerationRatio { get; set; }
    public double DecelerationRatio { get; set; }
    public int ZIndex { get; set; } = 2002;
    public double TargetDelaySeconds { get; set; }
    public double StartDelaySeconds { get; set; }
    public bool RetractLandingGearOnStart { get; set; }
    public bool LowerLandingGearOnStart { get; set; }
    public bool LowerLandingGearOnEnd { get; set; }
    public long? TargetViewId { get; set; }
    public long? TargetSceneId { get; set; }
}

public sealed class PathProductionSettingsService
{
    private readonly string _connectionString;

    public PathProductionSettingsService()
        : this(null)
    {
    }

    public PathProductionSettingsService(string? databasePath)
    {
        _connectionString = new SqliteConnectionStringBuilder 
        { DataSource = databasePath ?? SqlHelper.GetDatabasePath(), 
            ForeignKeys = true }.ToString();
        EnsureTable();
    }

    public PathProductionSettings Get(long sourceLayoutItemId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"SELECT TargetLayoutItemId,Action,DurationSeconds,ControlWidth,ControlHeight,
RotateWithPath,AutoReverse,IsDeferred,SpeedRatio,AccelerationRatio,DecelerationRatio,ZIndex,TargetDelaySeconds,RetractLandingGearOnStart,StartDelaySeconds,LowerLandingGearOnStart,LowerLandingGearOnEnd,TargetViewId,TargetSceneId,TargetControlId
FROM PathProductionSettings WHERE SourceLayoutItemId=@SourceId;";
        command.Parameters.AddWithValue("@SourceId", sourceLayoutItemId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return new PathProductionSettings { SourceLayoutItemId = sourceLayoutItemId };
        return new PathProductionSettings
        {
            SourceLayoutItemId = sourceLayoutItemId,
            TargetLayoutItemId = reader.IsDBNull(0) ? null : reader.GetInt64(0),
            Action = reader.GetString(1), DurationSeconds = reader.GetDouble(2),
            ControlWidth = reader.IsDBNull(3) ? null : reader.GetDouble(3),
            ControlHeight = reader.IsDBNull(4) ? null : reader.GetDouble(4),
            RotateWithPath = reader.GetInt32(5) != 0, AutoReverse = reader.GetInt32(6) != 0,
            IsDeferred = reader.GetInt32(7) != 0, SpeedRatio = reader.GetDouble(8),
            AccelerationRatio = reader.GetDouble(9), DecelerationRatio = reader.GetDouble(10),
            ZIndex = reader.GetInt32(11), TargetDelaySeconds = reader.GetDouble(12),
            RetractLandingGearOnStart = reader.GetInt32(13) != 0,
            StartDelaySeconds = reader.GetDouble(14),
            LowerLandingGearOnStart = reader.GetInt32(15) != 0,
            LowerLandingGearOnEnd = reader.GetInt32(16) != 0,
            TargetViewId = reader.IsDBNull(17) ? null : reader.GetInt64(17),
            TargetSceneId = reader.IsDBNull(18) ? null : reader.GetInt64(18),
            TargetControlId = reader.IsDBNull(19) ? null : reader.GetInt64(19)
        };
    }

    public void Save(PathProductionSettings value)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"INSERT INTO PathProductionSettings
(SourceLayoutItemId,TargetLayoutItemId,Action,DurationSeconds,ControlWidth,ControlHeight,RotateWithPath,AutoReverse,IsDeferred,SpeedRatio,AccelerationRatio,DecelerationRatio,ZIndex,TargetDelaySeconds,RetractLandingGearOnStart,StartDelaySeconds,LowerLandingGearOnStart,LowerLandingGearOnEnd,TargetViewId,TargetSceneId,TargetControlId)
VALUES(@SourceId,@TargetId,@Action,@Duration,@Width,@Height,@Rotate,@Reverse,@Deferred,@Speed,@Acceleration,@Deceleration,@ZIndex,@TargetDelay,@RetractGear,@StartDelay,@LowerGearStart,@LowerGearEnd,@TargetViewId,@TargetSceneId,@TargetControlId)
ON CONFLICT(SourceLayoutItemId) DO UPDATE SET TargetLayoutItemId=excluded.TargetLayoutItemId,Action=excluded.Action,
DurationSeconds=excluded.DurationSeconds,ControlWidth=excluded.ControlWidth,ControlHeight=excluded.ControlHeight,
RotateWithPath=excluded.RotateWithPath,AutoReverse=excluded.AutoReverse,IsDeferred=excluded.IsDeferred,
SpeedRatio=excluded.SpeedRatio,AccelerationRatio=excluded.AccelerationRatio,
DecelerationRatio=excluded.DecelerationRatio,ZIndex=excluded.ZIndex,TargetDelaySeconds=excluded.TargetDelaySeconds,
RetractLandingGearOnStart=excluded.RetractLandingGearOnStart,StartDelaySeconds=excluded.StartDelaySeconds,
LowerLandingGearOnStart=excluded.LowerLandingGearOnStart,LowerLandingGearOnEnd=excluded.LowerLandingGearOnEnd,
TargetViewId=excluded.TargetViewId,TargetSceneId=excluded.TargetSceneId,TargetControlId=excluded.TargetControlId;";
        command.Parameters.AddWithValue("@SourceId", value.SourceLayoutItemId);
        command.Parameters.AddWithValue("@TargetId", (object?)value.TargetLayoutItemId ?? DBNull.Value);
        command.Parameters.AddWithValue("@Action", value.Action);
        command.Parameters.AddWithValue("@Duration", value.DurationSeconds);
        command.Parameters.AddWithValue("@Width", (object?)value.ControlWidth ?? DBNull.Value);
        command.Parameters.AddWithValue("@Height", (object?)value.ControlHeight ?? DBNull.Value);
        command.Parameters.AddWithValue("@Rotate", value.RotateWithPath ? 1 : 0);
        command.Parameters.AddWithValue("@Reverse", value.AutoReverse ? 1 : 0);
        command.Parameters.AddWithValue("@Deferred", value.IsDeferred ? 1 : 0);
        command.Parameters.AddWithValue("@Speed", value.SpeedRatio);
        command.Parameters.AddWithValue("@Acceleration", value.AccelerationRatio);
        command.Parameters.AddWithValue("@Deceleration", value.DecelerationRatio);
        command.Parameters.AddWithValue("@ZIndex", value.ZIndex);
        command.Parameters.AddWithValue("@TargetDelay", value.TargetDelaySeconds);
        command.Parameters.AddWithValue("@RetractGear", value.RetractLandingGearOnStart ? 1 : 0);
        command.Parameters.AddWithValue("@StartDelay", value.StartDelaySeconds);
        command.Parameters.AddWithValue("@LowerGearStart", value.LowerLandingGearOnStart ? 1 : 0);
        command.Parameters.AddWithValue("@LowerGearEnd", value.LowerLandingGearOnEnd ? 1 : 0);
        command.Parameters.AddWithValue("@TargetViewId", (object?)value.TargetViewId ?? DBNull.Value);
        command.Parameters.AddWithValue("@TargetControlId", (object?)value.TargetControlId ?? DBNull.Value);
        command.Parameters.AddWithValue("@TargetSceneId", (object?)value.TargetSceneId ?? DBNull.Value);
        command.ExecuteNonQuery();
    }

    private void EnsureTable()
    {
        using var connection = Open(); using var command = connection.CreateCommand();
        command.CommandText = @"CREATE TABLE IF NOT EXISTS PathProductionSettings(
SourceLayoutItemId INTEGER PRIMARY KEY,TargetLayoutItemId INTEGER NULL,Action TEXT NOT NULL DEFAULT 'None',
DurationSeconds REAL NOT NULL DEFAULT 2,ControlWidth REAL NULL,ControlHeight REAL NULL,
RotateWithPath INTEGER NOT NULL DEFAULT 1,AutoReverse INTEGER NOT NULL DEFAULT 0,IsDeferred INTEGER NOT NULL DEFAULT 0,
SpeedRatio REAL NOT NULL DEFAULT 1,AccelerationRatio REAL NOT NULL DEFAULT 0,DecelerationRatio REAL NOT NULL DEFAULT 0,
ZIndex INTEGER NOT NULL DEFAULT 2002,TargetDelaySeconds REAL NOT NULL DEFAULT 0,
RetractLandingGearOnStart INTEGER NOT NULL DEFAULT 0,
StartDelaySeconds REAL NOT NULL DEFAULT 0,
LowerLandingGearOnStart INTEGER NOT NULL DEFAULT 0,
LowerLandingGearOnEnd INTEGER NOT NULL DEFAULT 0,
TargetViewId INTEGER NULL,
TargetSceneId INTEGER NULL,
FOREIGN KEY(SourceLayoutItemId) REFERENCES SceneItem(SceneItemId) ON DELETE CASCADE,
FOREIGN KEY(TargetLayoutItemId) REFERENCES SceneItem(SceneItemId) ON DELETE SET NULL);";
        command.ExecuteNonQuery();
        EnsureColumn(connection,"PathProductionSettings","TargetDelaySeconds","REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection,"PathProductionSettings","RetractLandingGearOnStart","INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(connection,"PathProductionSettings","StartDelaySeconds","REAL NOT NULL DEFAULT 0");
        EnsureColumn(connection,"PathProductionSettings","LowerLandingGearOnStart","INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(connection,"PathProductionSettings","LowerLandingGearOnEnd","INTEGER NOT NULL DEFAULT 0");
        EnsureColumn(connection,"PathProductionSettings","TargetViewId","INTEGER NULL");
        EnsureColumn(connection,"PathProductionSettings","TargetSceneId","INTEGER NULL");
        EnsureColumn(connection,"PathProductionSettings","TargetControlId","INTEGER NULL");
    }

    private static void EnsureColumn(SqliteConnection connection,string table,string column,string definition)
    {
        using var check=connection.CreateCommand();check.CommandText=$"PRAGMA table_info({table});";
        using var reader=check.ExecuteReader();bool exists=false;
        while(reader.Read())if(string.Equals(reader.GetString(1),column,StringComparison.OrdinalIgnoreCase)){exists=true;break;}
        reader.Close();if(exists)return;
        using var alter=connection.CreateCommand();alter.CommandText=$"ALTER TABLE {table} ADD COLUMN {column} {definition};";alter.ExecuteNonQuery();
    }

    private SqliteConnection Open() { var connection = new SqliteConnection(_connectionString); connection.Open(); return connection; }
}
