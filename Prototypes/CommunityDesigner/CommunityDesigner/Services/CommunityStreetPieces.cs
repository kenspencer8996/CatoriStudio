using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityStreetPieces
{
    public static void Add(CommunityGenerationPlan plan, StreetBlockDefinition block, double x, double y, bool junction, double z = 0)
    {
        StreetValidation.Validate(block);
        var instance = new WorldModelInstance { Name = block.Name, ModelPath = StreetDocument.Encode(block), SourceYUp = false, X = x, Y = y, Z = z };
        var points = block.Streets.SelectMany(s => s.Centerline.Points).ToArray();
        double margin = block.Streets.Max(s => StreetLayout.SidewalkInner(s) + s.SidewalkWidth);
        var bounds = new Rect(points.Min(p => p.X) + x, points.Min(p => p.Y) + y, points.Max(p => p.X) - points.Min(p => p.X), points.Max(p => p.Y) - points.Min(p => p.Y));
        if (!junction)
        {
            // Extend the road width perpendicular to its centerline only; endpoints touch junction mouths.
            bounds = bounds.Width > bounds.Height ? new Rect(bounds.X, bounds.Y - margin, bounds.Width, 2 * margin) : new Rect(bounds.X - margin, bounds.Y, 2 * margin, bounds.Height);
        }
        plan.Streets.Add(new CommunityPlannedStreet(instance, block, bounds, junction));
        plan.Paths.AddRange(StreetPathGeneration.Generate(block, instance.InstanceId, new TranslateTransform3D(x, y, z)));
    }

    public static void Straight(CommunityGenerationPlan plan, string name, Point3D from, Point3D to, string role)
    {
        var block = StreetPresets.Create("Straight street");
        block.Name = name;
        block.LayoutRole = role;
        var street = block.Streets.Single();
        street.Name = name;
        var center = from + (to - from) / 2;
        street.Centerline.Points[0].X = from.X - center.X;
        street.Centerline.Points[0].Y = from.Y - center.Y;
        street.Centerline.Points[0].Z = from.Z - center.Z;
        street.Centerline.Points[1].X = to.X - center.X;
        street.Centerline.Points[1].Y = to.Y - center.Y;
        street.Centerline.Points[1].Z = to.Z - center.Z;
        Add(plan, block, center.X, center.Y, false, center.Z);
    }
}
