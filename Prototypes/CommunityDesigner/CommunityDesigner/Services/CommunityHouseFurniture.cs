using CommunityDesigner.Models;
using ModelDesignerSharpDX.Models;
namespace CommunityDesigner.Services;
public static class CommunityHouseFurniture
{
    public static List<WorldModelInstance> Generate(WorldModelInstance building, BuildingDefinition definition, IReadOnlyList<CommunityFurnitureAsset> assets)
    {
        var result = new List<WorldModelInstance>();
        double width = definition.Width - 2 * definition.WallThickness - 4;
        double depth = definition.Depth - 2 * definition.WallThickness - 8;
        if (width < 8 || depth < 8)
        {
            return result;
        }
        var selected = new List<CommunityFurnitureAsset>();
        foreach (string category in new[] { "Bed", "Couch", "Chair", "Dresser" })
        {
            var asset = assets.FirstOrDefault(a => a.Name.Contains(category, StringComparison.OrdinalIgnoreCase) && !selected.Contains(a));
            if (asset is not null)
            {
                selected.Add(asset);
            }
        }
        selected.AddRange(assets.Where(a => !selected.Contains(a)).Take(4 - selected.Count));
        for (int index = 0; index < selected.Count; index++)
        {
            var asset = selected[index];
            var b = asset.Bounds;
            double targetHeight = asset.Name.Contains("Bed", StringComparison.OrdinalIgnoreCase) ? 2.5 : 4;
            double scale = Math.Min(Math.Min(Math.Min(6, width / 2 - 1) / b.SizeX, Math.Min(6, depth / 2 - 1) / b.SizeY), Math.Min(targetHeight, definition.Height - 1) / b.SizeZ);
            if (!double.IsFinite(scale) || scale <= 0)
            {
                continue;
            }
            double x = (index % 2 == 0 ? -.25 : .25) * width;
            double y = (index / 2 == 0 ? -.25 : .25) * depth + 2;
            double centerX = b.X + b.SizeX / 2;
            double centerY = b.Y + b.SizeY / 2;
            double bottom = b.Z + b.SizeZ / 2 - b.SizeZ * scale / 2;
            result.Add(new WorldModelInstance { Name = asset.Name, ModelPath = asset.Path, SourceYUp = true, ParentInstanceId = building.InstanceId, X = x - centerX, Y = y - centerY, Z = definition.FoundationHeight + .02 - bottom, ScaleX = scale, ScaleY = scale, ScaleZ = scale });
        }
        return result;
    }
    public static bool IsHouse(BuildingDefinition definition)
    {
        return definition.BuildingType.Contains("Residential", StringComparison.OrdinalIgnoreCase) || definition.BuildingType.Contains("House", StringComparison.OrdinalIgnoreCase) || definition.BuildingSubtype.Contains("House", StringComparison.OrdinalIgnoreCase) || definition.BuildingSubtype.Contains("Ranch", StringComparison.OrdinalIgnoreCase);
    }
}
