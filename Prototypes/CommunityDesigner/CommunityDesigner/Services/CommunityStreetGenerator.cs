using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityStreetGenerator
{
    public static void Generate(CommunityGenerationPlan plan)
    {
        var defaults = StreetPresets.Create("Straight street").Streets.Single();
        double length = WorldPathMetrics.Length(defaults.Centerline);
        double reach = 90;
        double spacing = length + 2 * reach;
        double tail = Math.Max(length, Math.Ceiling((double)plan.Options.IndustrialLotCount / Math.Max(1, 2 * (plan.Options.CrossStreetCount + plan.Options.EdgeStreetCount))) * (defaults.FrontageSpacing + 10));
        var xs = Enumerable.Range(0, plan.Options.EdgeStreetCount).Select(i => (i - (plan.Options.EdgeStreetCount - 1) / 2.0) * spacing).ToArray();
        var ys = Enumerable.Range(0, plan.Options.CrossStreetCount).Select(i => (i - (plan.Options.CrossStreetCount - 1) / 2.0) * spacing).ToArray();
        foreach (double x in xs)
        {
            foreach (double y in ys)
            {
                var junction = StreetPresets.Create("Intersection");
                junction.Name = $"Intersection {Array.IndexOf(ys, y) + 1}, {Array.IndexOf(xs, x) + 1}";
                foreach (var arm in junction.Streets)
                {
                    arm.Centerline.Points[0].X *= reach / 300;
                    arm.Centerline.Points[0].Y *= reach / 300;
                }
                Add(plan, junction, x, y, true);
            }
        }
        for (int row = 0; row < ys.Length; row++)
        {
            Road(plan, $"Cross street {row + 1}", ys[row], xs, true, reach, tail);
        }
        for (int column = 0; column < xs.Length; column++)
        {
            Road(plan, $"Edge street {column + 1}", xs[column], ys, false, reach, tail);
        }
    }
    private static void Road(CommunityGenerationPlan plan, string name, double fixedPosition, double[] crossings, bool horizontal, double reach, double tail)
    {
        double start = crossings.Length == 0 ? -tail : crossings[0] - reach - tail;
        int segment = 0;
        foreach (double crossing in crossings)
        {
            Segment(plan, name, ++segment, start, crossing - reach, fixedPosition, horizontal);
            start = crossing + reach;
        }
        double end = crossings.Length == 0 ? tail : crossings[^1] + reach + tail;
        Segment(plan, name, ++segment, start, end, fixedPosition, horizontal);
    }
    private static void Segment(CommunityGenerationPlan plan, string name, int number, double start, double end, double fixedPosition, bool horizontal)
    {
        var block = StreetPresets.Create("Straight street");
        block.Name = name + " / segment " + number;
        var street = block.Streets.Single();
        street.Name = name;
        double half = (end - start) / 2;
        street.Centerline.Points[0].X = horizontal ? -half : 0;
        street.Centerline.Points[0].Y = horizontal ? 0 : -half;
        street.Centerline.Points[1].X = horizontal ? half : 0;
        street.Centerline.Points[1].Y = horizontal ? 0 : half;
        Add(plan, block, horizontal ? (start + end) / 2 : fixedPosition, horizontal ? fixedPosition : (start + end) / 2, false);
    }
    private static void Add(CommunityGenerationPlan plan, StreetBlockDefinition block, double x, double y, bool junction)
    {
        StreetValidation.Validate(block);
        var instance = new WorldModelInstance { Name = block.Name, ModelPath = StreetDocument.Encode(block), SourceYUp = false, X = x, Y = y };
        var points = block.Streets.SelectMany(s => s.Centerline.Points).ToArray();
        double margin = block.Streets.Max(s => StreetLayout.SidewalkInner(s) + s.SidewalkWidth);
        var bounds = new Rect(points.Min(p => p.X) + x, points.Min(p => p.Y) + y, points.Max(p => p.X) - points.Min(p => p.X), points.Max(p => p.Y) - points.Min(p => p.Y));
        if (!junction)
        {
            // Extend the road width perpendicular to its centerline only; endpoints touch junction mouths.
            bounds = bounds.Width > bounds.Height ? new Rect(bounds.X, bounds.Y - margin, bounds.Width, 2 * margin) : new Rect(bounds.X - margin, bounds.Y, 2 * margin, bounds.Height);
        }
        plan.Streets.Add(new CommunityPlannedStreet(instance, block, bounds, junction));
        plan.Paths.AddRange(StreetPathGeneration.Generate(block, instance.InstanceId, new TranslateTransform3D(x, y, 0)));
    }
}
