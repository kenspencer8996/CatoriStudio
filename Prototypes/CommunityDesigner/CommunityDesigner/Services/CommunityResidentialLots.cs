using System.Windows;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityResidentialLots
{
    public static IReadOnlyList<WorldModelInstance> Generate(CommunitySceneSnapshot source)
    {
        var plan = new CommunityGenerationPlan(new CommunityGenerationOptions("Residential frontage", 0, 0, 0));
        var models = SceneWorldDocument.ReadModels(source.Document);
        foreach (var model in models.Where(model => StreetDocument.IsStreet(model.ModelPath)))
        {
            var block = StreetDocument.Read(model.ModelPath);
            if (block.Streets.Count != 1 || block.Streets[0].Curved || block.Streets[0].Centerline.Points.Count != 2
                || model.ScaleX != 1 || model.ScaleY != 1 || model.ScaleZ != 1 || model.RotationX != 0 || model.RotationY != 0)
            {
                continue;
            }
            var geometry = source.Geometry[model.InstanceId];
            var copy = StreetDocument.Clone(block, false);
            foreach (var point in copy.Streets[0].Centerline.Points)
            {
                var transformed = geometry.Transform.Transform(point.Position);
                point.X = transformed.X;
                point.Y = transformed.Y;
                point.Z = transformed.Z;
            }
            if (copy.Streets[0].Centerline.Points.Any(point => Math.Abs(point.Z) > .001))
            {
                continue;
            }
            var bounds = geometry.Bounds;
            plan.Streets.Add(new CommunityPlannedStreet(new WorldModelInstance { InstanceId = model.InstanceId, Name = model.Name }, copy,
                new Rect(bounds.X, bounds.Y, bounds.SizeX, bounds.SizeY), false));
        }
        var occupied = source.Geometry.Values.Select(geometry => new Rect(geometry.Bounds.X, geometry.Bounds.Y, geometry.Bounds.SizeX, geometry.Bounds.SizeY)).ToArray();
        CommunityLotGenerator.Generate(plan, occupied);
        var names = models.Select(model => model.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int number = 1;
        foreach (var lot in plan.Lots)
        {
            while (names.Contains("Residential lot " + number))
            {
                number++;
            }
            lot.Name = "Residential lot " + number++;
            names.Add(lot.Name);
        }
        return plan.Lots;
    }
}
