namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathConnection
{
    [System.Text.Json.Serialization.JsonRequired]
    public Guid ConnectionId {
        get;
        set;
    } = Guid.NewGuid();
    public string Name {
        get;
        set;
    } = "Connection";
    public Guid PathId {
        get;
        set;
    }
    public int PointIndex {
        get;
        set;
    }
}
