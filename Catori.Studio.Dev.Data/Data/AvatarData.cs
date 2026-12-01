using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public sealed class AvatarModel
{
    public long AvatarId { get; set; }
    public string Name { get; set; }=string.Empty;
    public string Description { get; set; }=string.Empty;
    public string SettingsJson { get; set; }=string.Empty;
    public override string ToString()=>Name;
}

public sealed class AvatarService
{
    private readonly string _cs;
    public AvatarService()
    {
        string databasePath = SqlHelper.GetDatabasePath();
        _cs =new SqliteConnectionStringBuilder{DataSource=databasePath,ForeignKeys=true}.ToString();
        EnsureTable(databasePath);
    }
    public IReadOnlyList<AvatarModel> GetAll()
    {
        using var c=new SqliteConnection(_cs);c.Open();using var cmd=c.CreateCommand();
        cmd.CommandText="SELECT AvatarId,Name,Description,SettingsJson FROM Avatar ORDER BY Name COLLATE NOCASE";
        using var r=cmd.ExecuteReader();var list=new List<AvatarModel>();
        while(r.Read())list.Add(new(){AvatarId=r.GetInt64(0),Name=r.GetString(1),Description=r.IsDBNull(2)?"":r.GetString(2),SettingsJson=r.GetString(3)});
        return list;
    }
    public long Save(AvatarModel a)
    {
        using var c=new SqliteConnection(_cs);c.Open();using var cmd=c.CreateCommand();
        cmd.CommandText=a.AvatarId==0?"INSERT INTO Avatar(Name,Description,SettingsJson) VALUES(@n,@d,@j);SELECT last_insert_rowid();":"UPDATE Avatar SET Name=@n,Description=@d,SettingsJson=@j WHERE AvatarId=@id;SELECT @id;";
        cmd.Parameters.AddWithValue("@n",a.Name.Trim());cmd.Parameters.AddWithValue("@d",a.Description);cmd.Parameters.AddWithValue("@j",a.SettingsJson);
        if(a.AvatarId!=0)cmd.Parameters.AddWithValue("@id",a.AvatarId);
        return a.AvatarId=Convert.ToInt64(cmd.ExecuteScalar());
    }
    public void Delete(long id){using var c=new SqliteConnection(_cs);c.Open();using var cmd=c.CreateCommand();cmd.CommandText="DELETE FROM Avatar WHERE AvatarId=@id";cmd.Parameters.AddWithValue("@id",id);cmd.ExecuteNonQuery();}
    public void ExportTo(string targetDatabasePath,AvatarModel avatar)
    {
        EnsureTable(targetDatabasePath);string cs=new SqliteConnectionStringBuilder{DataSource=targetDatabasePath}.ToString();
        using var c=new SqliteConnection(cs);c.Open();using var cmd=c.CreateCommand();
        cmd.CommandText="INSERT INTO Avatar(Name,Description,SettingsJson) VALUES(@n,@d,@j) ON CONFLICT(Name) DO UPDATE SET Description=excluded.Description,SettingsJson=excluded.SettingsJson";
        cmd.Parameters.AddWithValue("@n",avatar.Name);cmd.Parameters.AddWithValue("@d",avatar.Description);cmd.Parameters.AddWithValue("@j",avatar.SettingsJson);cmd.ExecuteNonQuery();
    }
    private static void EnsureTable(string path){using var c=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=path}.ToString());c.Open();using var cmd=c.CreateCommand();cmd.CommandText="CREATE TABLE IF NOT EXISTS Avatar(AvatarId INTEGER PRIMARY KEY AUTOINCREMENT,Name TEXT NOT NULL COLLATE NOCASE UNIQUE,Description TEXT NULL,SettingsJson TEXT NOT NULL);";cmd.ExecuteNonQuery();}
}
