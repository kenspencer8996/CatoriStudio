namespace StreetDesignerVisual.Models;
public sealed class StreetNetworkMetadata
{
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
    public List<StreetNetworkConnection> Connections
    {
        get;
        set;
    } = new();
}
