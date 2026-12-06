using Microsoft.Data.Sqlite;

namespace Catori.Studio.Dev.Data.Data;

public sealed class SceneLayoutComponentAssignmentService
{
    private readonly string _connectionString;
    public SceneLayoutComponentAssignmentService()
    {
        _connectionString=new SqliteConnectionStringBuilder 
        { 
            DataSource=SqlHelper.GetDatabasePath(),ForeignKeys=true 
        }.ToString();
        EnsureTable();
    }
    public void Assign(long layoutItemId,long componentId)
    {
        if(layoutItemId<=0)throw new InvalidOperationException("Save the layout item before assigning a component.");
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText=@"INSERT INTO ViewComponentAssignment(SceneGeometryId,StudioLayoutComponentId)
VALUES(@ItemId,@ComponentId) ON CONFLICT(SceneGeometryId) DO UPDATE SET StudioLayoutComponentId=excluded.StudioLayoutComponentId;";
        command.Parameters.AddWithValue("@ItemId",layoutItemId);command.Parameters.AddWithValue("@ComponentId",componentId);command.ExecuteNonQuery();
    }
    public StudioViewComponentModel? GetAssigned(long layoutItemId)
    {
        using var connection=Open();using var command=connection.CreateCommand();
        command.CommandText=@"SELECT c.StudioLayoutComponentId,c.Name,c.ImagePath,c.Description,c.InitialWidth,c.InitialHeight,c.ComponentKind,c.DefinitionPath
FROM ViewComponentAssignment a JOIN StudioViewComponent c ON c.StudioLayoutComponentId=a.StudioLayoutComponentId
WHERE a.SceneGeometryId=@ItemId;";command.Parameters.AddWithValue("@ItemId",layoutItemId);
        using var reader=command.ExecuteReader();return reader.Read()?new StudioViewComponentModel
        {StudioLayoutComponentId=reader.GetInt64(0),Name=reader.GetString(1),ImagePath=reader.GetString(2),Description=reader.IsDBNull(3)?string.Empty:reader.GetString(3),InitialWidth=reader.GetDouble(4),InitialHeight=reader.GetDouble(5),ComponentKind=reader.GetString(6),DefinitionPath=reader.GetString(7)}:null;
    }
    private void EnsureTable()
    {
        using var connection=Open();using var command=connection.CreateCommand();command.CommandText=@"CREATE TABLE IF NOT EXISTS ViewComponentAssignment(
SceneGeometryId INTEGER PRIMARY KEY,StudioLayoutComponentId INTEGER NOT NULL,
FOREIGN KEY(SceneGeometryId) REFERENCES SceneItem(SceneItemId) ON DELETE CASCADE,
FOREIGN KEY(StudioLayoutComponentId) REFERENCES StudioViewComponent(StudioLayoutComponentId) ON DELETE CASCADE);";command.ExecuteNonQuery();
    }
    private SqliteConnection Open(){var connection=new SqliteConnection(_connectionString);connection.Open();return connection;}
}
