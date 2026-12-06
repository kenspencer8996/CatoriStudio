using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Models;
public sealed class StreetLayoutInformation
{
    public Dictionary<string, List<Point3D>> Boundaries
    {
        get;
    } = new();
    public List<StreetFrontage> Frontage
    {
        get;
    } = new();
    public List<StreetAccessoryLocation> Accessories
    {
        get;
    } = new();
}
