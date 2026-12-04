namespace CommunityDesigner.Models;
public sealed class CommunityMetadata
{
    public string Name { get; set; } = "Community";
    public int SchemaVersion
    {
        get;
        set;
    } = 1;
    public bool SnappingEnabled
    {
        get;
        set;
    } = true;
    public List<CommunityConnection> Connections
    {
        get;
        set;
    } = new();
}
