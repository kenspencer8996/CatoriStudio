using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityStreetRoles
{
    public static bool IsEdge(WorldModelInstance model)
    {
        if (!StreetDocument.IsStreet(model.ModelPath))
        {
            return false;
        }
        var block = StreetDocument.Read(model.ModelPath);
        return block.LayoutRole is "Edge" or "Outside" || block.LayoutRole.Length == 0 && block.Streets.Any(s => s.Name.StartsWith("Edge street ", StringComparison.Ordinal));
    }
    public static bool IsOutside(WorldModelInstance model)
    {
        return StreetDocument.IsStreet(model.ModelPath) && StreetDocument.Read(model.ModelPath).LayoutRole == "Outside";
    }
}
