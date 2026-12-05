using ModelDesignerSharpDX.Models;
namespace CommunityDesigner.Models;
public sealed class CommunityBuildingPlan
{
    public List<WorldModelInstance> Models
    {
        get;
    } = new();
    public int Buildings
    {
        get;
        set;
    }
    public int Furniture
    {
        get;
        set;
    }
    public List<string> Skipped
    {
        get;
    } = new();
}
