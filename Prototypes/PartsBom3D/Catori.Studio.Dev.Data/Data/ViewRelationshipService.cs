using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace Catori.Studio.Dev.Data.Data;

public sealed class ViewRelationshipTarget
{
    public long TargetLayoutItemId { get; set; }
    public string TargetName { get; set; }=string.Empty;
    public string TargetType { get; set; }=string.Empty;
    public bool IsConnected { get; set; }
    public string RelationshipType { get; set; }="OperatesOn";
    public string Role { get; set; }=string.Empty;
    public int Sequence { get; set; }
    public bool IsEnabled { get; set; }=true;
}

public sealed class RobotPathAssignment
{
    public long SreenId { get; set; }
    public long RobotLayoutItemId { get; set; }
    public long? PickupPathItemId { get; set; }
    public long? DropPathItemId { get; set; }
    public int? OutputPartId { get; set; }
    public bool ReleasePartAtDrop { get; set; }=true;
}

public sealed class ViewRelationshipService
{
    private readonly string _connectionString;
    public ViewRelationshipService()
    {
        string databasePath = SqlHelper.GetDatabasePath();
        _connectionString =new SqliteConnectionStringBuilder { DataSource=databasePath,ForeignKeys=true }.ToString();
        _ = new ViewDesignerTool.Objects.Data.ViewSceneRepository();
        EnsureTable();
    }

    public List<ViewRelationshipTarget> GetPathTargets(long locationId,long sourceLayoutItemId)
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText=@"SELECT target.SceneGeometryId,target.ItemName,target.ItemType,
relationship.RelationshipId,relationship.RelationshipType,relationship.Sequence,
relationship.MetadataJson,relationship.IsEnabled
FROM SceneItemView target
LEFT JOIN ViewRelationship relationship
 ON relationship.SourceLayoutItemId=@SourceId
 AND relationship.TargetLayoutItemId=target.SceneGeometryId
WHERE target.LayoutSceneId IN (SELECT LayoutSceneId FROM ViewScene WHERE LayoutItemId=@ViewId)
 AND target.LayoutSceneId = (SELECT LayoutSceneId FROM SceneItemView WHERE SceneGeometryId=@SourceId)
 AND lower(target.ItemType) IN ('path','pline','polyline','line')
ORDER BY target.ItemName;";
        command.Parameters.AddWithValue("@SourceId",sourceLayoutItemId);
        command.Parameters.AddWithValue("@ViewId",locationId);
        using var reader=command.ExecuteReader();List<ViewRelationshipTarget> result=[];
        while(reader.Read())
        {
            bool connected=!reader.IsDBNull(3);
            result.Add(new ViewRelationshipTarget
            {
                TargetLayoutItemId=reader.GetInt64(0),TargetName=reader.GetString(1),TargetType=reader.GetString(2),
                IsConnected=connected,
                RelationshipType=connected?reader.GetString(4):"OperatesOn",
                Sequence=connected?reader.GetInt32(5):0,
                Role=connected?ReadRole(reader.IsDBNull(6)?null:reader.GetString(6)):string.Empty,
                IsEnabled=!connected||reader.GetInt32(7)!=0
            });
        }
        return result;
    }

    public RobotPathAssignment GetRobotPathAssignment(long locationId,long robotLayoutItemId)
    {
        using var connection=Open();
        using var command=connection.CreateCommand();
        command.CommandText=@"SELECT PickupPathItemId,DropPathItemId,OutputPartId,ReleasePartAtDrop
FROM RobotPathAssignment WHERE RobotLayoutItemId=@RobotId;";
        command.Parameters.AddWithValue("@RobotId",robotLayoutItemId);
        using var reader=command.ExecuteReader();
        if(reader.Read())
        {
            return new RobotPathAssignment
            {
                RobotLayoutItemId=robotLayoutItemId,
                PickupPathItemId=reader.IsDBNull(0)?null:reader.GetInt64(0),
                DropPathItemId=reader.IsDBNull(1)?null:reader.GetInt64(1),
                OutputPartId=reader.IsDBNull(2)?null:reader.GetInt32(2),
                ReleasePartAtDrop=reader.GetInt32(3)!=0
            };
        }

        // Import older relationship rows when their role identified Pickup/Drop.
        var legacy=GetPathTargets(locationId,robotLayoutItemId).Where(x=>x.IsConnected).ToList();
        var assignment=new RobotPathAssignment
        {
            RobotLayoutItemId=robotLayoutItemId,
            PickupPathItemId=legacy.FirstOrDefault(x=>IsRole(x,"Pickup"))?.TargetLayoutItemId,
            DropPathItemId=legacy.FirstOrDefault(x=>IsRole(x,"Drop"))?.TargetLayoutItemId
        };
        if(assignment.PickupPathItemId.HasValue||assignment.DropPathItemId.HasValue)
            SaveRobotPathAssignment(assignment);
        return assignment;
    }

    private static void ValidateSceneReference(SqliteConnection connection, long sourceId, long? targetId)
    {
        if (!targetId.HasValue)
        {
            return;
        }
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT 1 FROM SceneItemView source JOIN SceneItemView target
            ON source.LayoutSceneId = target.LayoutSceneId
            WHERE source.SceneGeometryId = $source AND target.SceneGeometryId = $target;
            """;
        command.Parameters.AddWithValue("$source", sourceId);
        command.Parameters.AddWithValue("$target", targetId.Value);
        if (command.ExecuteScalar() is null)
        {
            throw new InvalidOperationException("Select a path in the same scene as the robot.");
        }
    }

    public void SaveRobotPathAssignment(RobotPathAssignment assignment)
    {
        using var connection=Open();
        ValidateAssignmentReference(connection,"SceneGeometry","SceneGeometryId",
            assignment.RobotLayoutItemId,"robot");
        if(assignment.PickupPathItemId is long pickupId)
            ValidateAssignmentReference(connection,"SceneGeometry","SceneGeometryId",pickupId,"pickup path");
        if(assignment.DropPathItemId is long dropId)
            ValidateAssignmentReference(connection,"SceneGeometry","SceneGeometryId",dropId,"drop path");
        ValidateSceneReference(connection, assignment.RobotLayoutItemId, assignment.PickupPathItemId);
        ValidateSceneReference(connection, assignment.RobotLayoutItemId, assignment.DropPathItemId);
        if(assignment.OutputPartId is int outputPartId)
            ValidateAssignmentReference(connection,"Parts","part_id",outputPartId,"finished part");

        using var command=connection.CreateCommand();
        command.CommandText=@"INSERT INTO RobotPathAssignment
(RobotLayoutItemId,PickupPathItemId,DropPathItemId,OutputPartId,ReleasePartAtDrop)
VALUES(@RobotId,@PickupId,@DropId,@OutputPartId,@ReleasePart)
ON CONFLICT(RobotLayoutItemId) DO UPDATE SET
PickupPathItemId=excluded.PickupPathItemId,DropPathItemId=excluded.DropPathItemId,
OutputPartId=excluded.OutputPartId,ReleasePartAtDrop=excluded.ReleasePartAtDrop;";
        command.Parameters.AddWithValue("@RobotId",assignment.RobotLayoutItemId);
        command.Parameters.AddWithValue("@PickupId",(object?)assignment.PickupPathItemId??DBNull.Value);
        command.Parameters.AddWithValue("@DropId",(object?)assignment.DropPathItemId??DBNull.Value);
        command.Parameters.AddWithValue("@OutputPartId",(object?)assignment.OutputPartId??DBNull.Value);
        command.Parameters.AddWithValue("@ReleasePart",assignment.ReleasePartAtDrop?1:0);
        command.ExecuteNonQuery();
    }

    private static void ValidateAssignmentReference(SqliteConnection connection,string table,string idColumn,
        long id,string description)
    {
        using var command=connection.CreateCommand();
        command.CommandText=$"SELECT 1 FROM {table} WHERE {idColumn}=@Id LIMIT 1;";
        command.Parameters.AddWithValue("@Id",id);
        if(command.ExecuteScalar()==null)
            throw new InvalidOperationException(
                $"The selected {description} (ID {id}) no longer exists. Close this dialog, save/reload the layout, and select the connection again.");
    }
    private static void EnsureColumn(SqliteConnection connection,string table,string column,string definition)
    {
        using var check=connection.CreateCommand();check.CommandText=$"PRAGMA table_info({table});";
        using var reader=check.ExecuteReader();bool exists=false;
        while(reader.Read())if(string.Equals(reader.GetString(1),column,StringComparison.OrdinalIgnoreCase)){exists=true;break;}
        reader.Close();if(exists)return;
        using var alter=connection.CreateCommand();alter.CommandText=$"ALTER TABLE {table} ADD COLUMN {column} {definition};";alter.ExecuteNonQuery();
    }

    private static bool IsRole(ViewRelationshipTarget target,string role)
        =>string.Equals(target.Role,role,StringComparison.OrdinalIgnoreCase)
          ||string.Equals(target.RelationshipType,role,StringComparison.OrdinalIgnoreCase);

    public void Save(long locationId,long sourceLayoutItemId,IEnumerable<ViewRelationshipTarget> targets)
    {
        using var connection=Open();using var transaction=connection.BeginTransaction();
        foreach(var target in targets)
        {
            using var command=connection.CreateCommand();command.Transaction=transaction;
            if(!target.IsConnected)
            {
                command.CommandText=@"DELETE FROM ViewRelationship
WHERE SourceLayoutItemId=@SourceId AND TargetLayoutItemId=@TargetId;";
            }
            else
            {
                command.CommandText=@"INSERT INTO ViewRelationship
(ViewId,SourceLayoutItemId,TargetLayoutItemId,RelationshipType,Sequence,MetadataJson,IsEnabled)
VALUES(@ViewId,@SourceId,@TargetId,@Type,@Sequence,@Metadata,@Enabled)
ON CONFLICT(SourceLayoutItemId,TargetLayoutItemId) DO UPDATE SET
ViewId=excluded.ViewId,RelationshipType=excluded.RelationshipType,Sequence=excluded.Sequence,MetadataJson=excluded.MetadataJson,IsEnabled=excluded.IsEnabled;";
                command.Parameters.AddWithValue("@ViewId",locationId);
                command.Parameters.AddWithValue("@Type",string.IsNullOrWhiteSpace(target.RelationshipType)?"OperatesOn":target.RelationshipType.Trim());
                command.Parameters.AddWithValue("@Sequence",target.Sequence);
                command.Parameters.AddWithValue("@Metadata",JsonSerializer.Serialize(new { role=target.Role.Trim() }));
                command.Parameters.AddWithValue("@Enabled",target.IsEnabled?1:0);
            }
            command.Parameters.AddWithValue("@SourceId",sourceLayoutItemId);
            command.Parameters.AddWithValue("@TargetId",target.TargetLayoutItemId);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private void EnsureTable()
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText=@"CREATE TABLE IF NOT EXISTS ViewRelationship(
RelationshipId INTEGER PRIMARY KEY AUTOINCREMENT,
ViewId INTEGER NOT NULL,
SourceLayoutItemId INTEGER NOT NULL,
TargetLayoutItemId INTEGER NOT NULL,
RelationshipType TEXT NOT NULL,
Sequence INTEGER NOT NULL DEFAULT 0,
MetadataJson TEXT NULL,
IsEnabled INTEGER NOT NULL DEFAULT 1,
FOREIGN KEY(SourceLayoutItemId) REFERENCES SceneItem(SceneItemId) ON DELETE CASCADE,
FOREIGN KEY(TargetLayoutItemId) REFERENCES SceneItem(SceneItemId) ON DELETE CASCADE,
UNIQUE(SourceLayoutItemId,TargetLayoutItemId));
CREATE INDEX IF NOT EXISTS IX_ViewRelationship_ViewId ON ViewRelationship(ViewId);
CREATE INDEX IF NOT EXISTS IX_ViewRelationship_Target ON ViewRelationship(TargetLayoutItemId);";
        command.CommandText+=@"
CREATE TABLE IF NOT EXISTS RobotPathAssignment(
RobotLayoutItemId INTEGER PRIMARY KEY,
PickupPathItemId INTEGER NULL,
DropPathItemId INTEGER NULL,
FOREIGN KEY(RobotLayoutItemId) REFERENCES SceneItem(SceneItemId) ON DELETE CASCADE,
FOREIGN KEY(PickupPathItemId) REFERENCES SceneItem(SceneItemId) ON DELETE SET NULL,
FOREIGN KEY(DropPathItemId) REFERENCES SceneItem(SceneItemId) ON DELETE SET NULL);";
        command.ExecuteNonQuery();
        EnsureColumn(connection,"RobotPathAssignment","OutputPartId","INTEGER NULL");
        EnsureColumn(connection,"RobotPathAssignment","ReleasePartAtDrop","INTEGER NOT NULL DEFAULT 1");
    }
    private static string ReadRole(string? metadata)
    {
        if(string.IsNullOrWhiteSpace(metadata))return string.Empty;
        try
        {
            using JsonDocument json=JsonDocument.Parse(metadata);
            return json.RootElement.TryGetProperty("role",out var role)?role.GetString()??string.Empty:string.Empty;
        }
        catch(JsonException){return string.Empty;}
    }
    private SqliteConnection Open(){var connection=new SqliteConnection(_connectionString);connection.Open();return connection;}
}
