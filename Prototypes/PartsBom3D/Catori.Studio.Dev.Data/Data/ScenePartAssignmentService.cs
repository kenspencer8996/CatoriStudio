using ViewDesignerTool.Objects.Data;
using Microsoft.Data.Sqlite;
using Catori.Studio.Dev.Data.Entities;
namespace Catori.Studio.Dev.Data.Data;
public sealed class ScenePartAssignmentService
{
    private readonly string _connectionString;
    public ScenePartAssignmentService()
    {
        _connectionString = SqlHelper.GetDatabasePath();
        EnsureTables();
    }
   
    public int GetCapacity(long itemId,int defaultCapacity=1)
    {
        using var connection = SqlHelper.GetConnection();
        connection.Open();

        using var cmd=connection.CreateCommand();
        cmd.CommandText="SELECT part_capacity FROM ViewProductionAsset WHERE location_layout_item_id=@Id;";
        cmd.Parameters.AddWithValue("@Id",itemId);
        object? value=cmd.ExecuteScalar();return value==null||value==DBNull.Value?Math.Max(1,defaultCapacity):Convert.ToInt32(value);
    }
    public void SaveCapacity(long itemId,string assetType,int capacity)
    {
        if(itemId<=0)throw new InvalidOperationException("Save the layout item before assigning Parts.");
        if(capacity<0)throw new ArgumentOutOfRangeException(nameof(capacity));
        Execute(@"INSERT INTO ViewProductionAsset(location_layout_item_id,asset_type,part_capacity) VALUES(@Id,@Type,@Capacity)
ON CONFLICT(location_layout_item_id) DO UPDATE SET asset_type=excluded.asset_type,part_capacity=excluded.part_capacity;",("@Id",itemId),("@Type",assetType),("@Capacity",capacity));
    }
    public void AssignPart(long itemId,int partId)
    {
        if(itemId<=0)throw new InvalidOperationException("Save the layout item before assigning Parts.");
        using var c= SqlHelper.GetConnection();
        c.Open();
        using var transaction=c.BeginTransaction();
        using(var asset=c.CreateCommand())
        {
            asset.Transaction=transaction;
            asset.CommandText=@"INSERT INTO ViewProductionAsset(location_layout_item_id,asset_type,part_capacity)
VALUES(@Item,'ProductionAsset',1)
ON CONFLICT(location_layout_item_id) DO NOTHING;";
            asset.Parameters.AddWithValue("@Item",itemId);
            asset.ExecuteNonQuery();
        }
        using(var assignment=c.CreateCommand())
        {
            assignment.Transaction=transaction;
            assignment.CommandText=@"INSERT INTO ViewProductionAssetPart(location_layout_item_id,part_id,assigned_at)
VALUES(@Item,@Part,datetime('now'))
ON CONFLICT(location_layout_item_id) DO UPDATE SET part_id=excluded.part_id,assigned_at=excluded.assigned_at;";
            assignment.Parameters.AddWithValue("@Item",itemId);
            assignment.Parameters.AddWithValue("@Part",partId);
            assignment.ExecuteNonQuery();
        }
        transaction.Commit();
    }
    public void RemovePart(long itemId)
    {
        Execute(
            @"DELETE FROM ViewProductionAssetPart
          WHERE location_layout_item_id = @Id;",
            ("@Id", itemId));
    }
    public ScenePartAssignment? GetAssignment(long itemId)
    {
        using var c= SqlHelper.GetConnection();
        c.Open();
        using var cmd=c.CreateCommand();
        cmd.CommandText=@"SELECT a.location_layout_item_id,a.part_id,p.part_name,p.image_path FROM ViewProductionAssetPart a JOIN Parts p ON p.part_id=a.part_id WHERE a.location_layout_item_id=@Id;";
        cmd.Parameters.AddWithValue("@Id",itemId);
        using var r=cmd.ExecuteReader();
        return r.Read()?new ScenePartAssignment 
        { 
            SceneGeometryId=r.GetInt64(0),PartId=r.GetInt32(1),PartName=r.GetString(2),ImagePath=r.IsDBNull(3)?null:r.GetString(3) 
        }:null;
    }
    private void EnsureTables()
    {
        Execute(@"CREATE TABLE IF NOT EXISTS ViewProductionAsset(location_layout_item_id INTEGER PRIMARY KEY,asset_type TEXT NOT NULL,part_capacity INTEGER NOT NULL DEFAULT 1 CHECK(part_capacity>=0),FOREIGN KEY(location_layout_item_id) REFERENCES SceneItem(SceneItemId) ON DELETE CASCADE);");
        Execute(@"CREATE TABLE IF NOT EXISTS ViewProductionAssetPart(location_production_asset_part_id INTEGER PRIMARY KEY AUTOINCREMENT,location_layout_item_id INTEGER NOT NULL UNIQUE,part_id INTEGER NOT NULL,assigned_at TEXT NOT NULL DEFAULT(datetime('now')),FOREIGN KEY(location_layout_item_id) REFERENCES ViewProductionAsset(location_layout_item_id) ON DELETE CASCADE,FOREIGN KEY(part_id) REFERENCES Parts(part_id));");
    }
    private void Execute(string sql,params (string,object)[] values)
    {
        using var c= SqlHelper.GetConnection();
        c.Open();
        using var cmd=c.CreateCommand();
        cmd.CommandText=sql;
        foreach(var v in values)
        {
            cmd.Parameters.AddWithValue(v.Item1,v.Item2);
        }
        cmd.ExecuteNonQuery();
    }
   
}
