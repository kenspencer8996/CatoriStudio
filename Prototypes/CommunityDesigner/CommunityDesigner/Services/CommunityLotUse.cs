using ModelDesignerSharpDX.Models;
namespace CommunityDesigner.Services;
public static class CommunityLotUse
{
    public static bool Matches(LotType type, BuildingDefinition building)
    {
        if (type == LotType.Residential)
        {
            return CommunityHouseFurniture.IsHouse(building);
        }
        return !CommunityHouseFurniture.IsHouse(building)
            && (building.BuildingType.Contains("Industrial", StringComparison.OrdinalIgnoreCase)
                || building.BuildingSubtype.Contains("Factory", StringComparison.OrdinalIgnoreCase)
                || building.BuildingSubtype.Contains("Warehouse", StringComparison.OrdinalIgnoreCase));
    }
}
