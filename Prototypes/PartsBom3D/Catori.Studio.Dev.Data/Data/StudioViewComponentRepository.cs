using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public sealed class StudioViewComponentRepository
{
    private readonly string _connectionString;
    public StudioViewComponentRepository()
    {
        _connectionString=new SqliteConnectionStringBuilder 
        { 
            DataSource=SqlHelper.GetDatabasePath(),ForeignKeys=true 
        }.ToString();
        EnsureTable();
    }

    public IReadOnlyList<StudioViewComponentEntity> GetAll()
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText=@"SELECT StudioLayoutComponentId,Name,ImagePath,Description,InitialWidth,InitialHeight,ComponentKind,DefinitionPath
FROM StudioViewComponent ORDER BY Name COLLATE NOCASE;";
        using var reader=command.ExecuteReader();var result=new List<StudioViewComponentEntity>();
        while(reader.Read())result.Add(Read(reader));
        return result;
    }

    public long Save(StudioViewComponentEntity component)
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText=component.StudioLayoutComponentId==0
            ?@"INSERT INTO StudioViewComponent(Name,ImagePath,Description,InitialWidth,InitialHeight,ComponentKind,DefinitionPath)
VALUES(@Name,@ImagePath,@Description,@Width,@Height,@Kind,@DefinitionPath); SELECT last_insert_rowid();"
            :@"UPDATE StudioViewComponent SET Name=@Name,ImagePath=@ImagePath,Description=@Description,
InitialWidth=@Width,InitialHeight=@Height,ComponentKind=@Kind,DefinitionPath=@DefinitionPath WHERE StudioLayoutComponentId=@Id; SELECT @Id;";
        if(component.StudioLayoutComponentId!=0)command.Parameters.AddWithValue("@Id",component.StudioLayoutComponentId);
        AddParameters(command,component);
        return component.StudioLayoutComponentId=Convert.ToInt64(command.ExecuteScalar());
    }

    public bool Delete(long id)
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText="DELETE FROM StudioViewComponent WHERE StudioLayoutComponentId=@Id;";
        command.Parameters.AddWithValue("@Id",id);return command.ExecuteNonQuery()>0;
    }

    private void EnsureTable()
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText=@"CREATE TABLE IF NOT EXISTS StudioViewComponent(
StudioLayoutComponentId INTEGER PRIMARY KEY AUTOINCREMENT,
Name TEXT NOT NULL COLLATE NOCASE UNIQUE,
ImagePath TEXT NOT NULL,
Description TEXT NULL,
InitialWidth REAL NOT NULL DEFAULT 100 CHECK(InitialWidth>0),
InitialHeight REAL NOT NULL DEFAULT 100 CHECK(InitialHeight>0));";
        command.ExecuteNonQuery();EnsureColumn(connection,"ComponentKind","TEXT NOT NULL DEFAULT 'Image'");EnsureColumn(connection,"DefinitionPath","TEXT NOT NULL DEFAULT ''");
    }
    private SqliteConnection Open(){var connection=new SqliteConnection(_connectionString);connection.Open();return connection;}
    private static void AddParameters(SqliteCommand command,StudioViewComponentEntity component)
    {
        command.Parameters.AddWithValue("@Name",component.Name);
        command.Parameters.AddWithValue("@ImagePath",component.ImagePath);
        command.Parameters.AddWithValue("@Description",(object?)component.Description??DBNull.Value);
        command.Parameters.AddWithValue("@Width",component.InitialWidth);
        command.Parameters.AddWithValue("@Height",component.InitialHeight);
        command.Parameters.AddWithValue("@Kind",component.ComponentKind);
        command.Parameters.AddWithValue("@DefinitionPath",component.DefinitionPath);
    }
    private static StudioViewComponentEntity Read(SqliteDataReader reader)=>new()
    {
        StudioLayoutComponentId=reader.GetInt64(0),Name=reader.GetString(1),ImagePath=reader.GetString(2),
        Description=reader.IsDBNull(3)?string.Empty:reader.GetString(3),InitialWidth=reader.GetDouble(4),InitialHeight=reader.GetDouble(5),ComponentKind=reader.GetString(6),DefinitionPath=reader.GetString(7)
    };
    private static void EnsureColumn(SqliteConnection connection,string name,string definition)
    {using var check=connection.CreateCommand();check.CommandText="SELECT COUNT(*) FROM pragma_table_info('StudioViewComponent') WHERE name=@Name;";check.Parameters.AddWithValue("@Name",name);if(Convert.ToInt32(check.ExecuteScalar())>0)return;using var add=connection.CreateCommand();add.CommandText=$"ALTER TABLE StudioViewComponent ADD COLUMN {name} {definition};";add.ExecuteNonQuery();}
}
