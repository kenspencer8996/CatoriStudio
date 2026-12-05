using System.Windows;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityBuildingGenerator
{
    public static CommunityBuildingPlan Generate(CommunitySceneSnapshot source, CommunityBuildingRequest request, IReadOnlyList<CommunityBuildingChoice> catalog, IReadOnlyList<CommunityFurnitureAsset> furniture, IReadOnlyList<Guid> lots, Point3D? surface = null)
    {
        var candidates = catalog.Where(c => c.Definition is not null && (request.Type == CommunityBuildingLibrary.RandomType || c.Type == request.Type) && (request.Choice is null || c.Path == request.Choice.Path)).ToArray();
        if (candidates.Length == 0)
        {
            throw new ArgumentException("No building definitions match the chosen type.");
        }
        var plan = new CommunityBuildingPlan();
        var models = SceneWorldDocument.ReadModels(source.Document);
        var targets = surface.HasValue ? new WorldModelInstance?[] { null } : lots.Select(id => models.Single(m => m.InstanceId == id && IndustrialLotDocument.IsLot(m.ModelPath))).ToArray();
        foreach (var lot in targets)
        {
            if (lot is not null && models.Any(m => m.ParentInstanceId == lot.InstanceId))
            {
                plan.Skipped.Add(lot.Name + " is already populated.");
                continue;
            }
            var compatible = lot is null ? candidates : candidates.Where(candidate => CommunityLotUse.Matches(IndustrialLotDocument.Read(lot.ModelPath).LotType, candidate.Definition!)).ToArray();
            if (compatible.Length == 0)
            {
                plan.Skipped.Add(lot!.Name + " has no compatible " + IndustrialLotDocument.Read(lot.ModelPath).LotType + " building in the selected type.");
                continue;
            }
            var choice = compatible[Random.Shared.Next(compatible.Length)];
            var building = CommunityBuildingPlacement.Prepare(choice, lot, source, surface ?? new Point3D());
            var transform = CommunityInsertedJunction.Transform(new Point3D(building.X, building.Y, building.Z), building.RotationZ);
            var scale = Matrix3D.Identity;
            scale.Scale(new Vector3D(building.ScaleX, building.ScaleY, building.ScaleZ));
            scale.Append(transform);
            if (lot is not null)
            {
                scale.Append(source.Geometry[lot.InstanceId].Transform);
            }
            var bounds = new MatrixTransform3D(scale).TransformBounds(choice.Bounds);
            var area = new Rect(bounds.X, bounds.Y, bounds.SizeX, bounds.SizeY);
            if (source.Geometry.Where(p => p.Key != lot?.InstanceId).Any(p => CommunityLotGenerator.Overlaps(area, new Rect(p.Value.Bounds.X, p.Value.Bounds.Y, p.Value.Bounds.SizeX, p.Value.Bounds.SizeY))))
            {
                plan.Skipped.Add((lot?.Name ?? "This position") + " is obstructed.");
                continue;
            }
            plan.Models.Add(building);
            plan.Buildings++;
            if (request.FurnishHouses && CommunityHouseFurniture.IsHouse(choice.Definition!))
            {
                var items = CommunityHouseFurniture.Generate(building, choice.Definition!, furniture);
                plan.Models.AddRange(items);
                plan.Furniture += items.Count;
            }
        }
        return plan;
    }
}
