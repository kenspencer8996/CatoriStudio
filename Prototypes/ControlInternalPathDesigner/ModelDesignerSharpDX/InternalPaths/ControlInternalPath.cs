using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPath
{
    [System.Text.Json.Serialization.JsonRequired]
    public Guid PathId
    {
        get;
        set;
    } = Guid.NewGuid();
    public string Name
    {
        get;
        set;
    } = "Internal path";
    public bool AutoNameFromControl
    {
        get;
        set;
    }
    public List<WorldPathPoint> Points
    {
        get;
        set;
    } = new();
}
