using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPath
{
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
    public List<WorldPathPoint> Points
    {
        get;
        set;
    } = new();
}
