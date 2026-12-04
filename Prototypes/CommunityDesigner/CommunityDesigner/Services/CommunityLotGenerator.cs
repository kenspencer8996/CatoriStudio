using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityLotGenerator
{
    public static void Generate(CommunityGenerationPlan plan)
    {
        var occupied = plan.Streets.Select(s => s.Footprint).ToList();
        foreach (var road in plan.Streets.Where(s => !s.IsJunction))
        {
            var street = road.Definition.Streets.Single();
            var first = street.Centerline.Points[0].Position;
            var last = street.Centerline.Points[^1].Position;
            var tangent = last - first;
            double length = tangent.Length;
            tangent.Normalize();
            double width = street.FrontageSpacing;
            double depth = street.LotDepth;
            double setback = StreetLayout.SidewalkInner(street) + street.SidewalkWidth + 10 + depth / 2;
            foreach (int side in new[] { 1, -1 })
            {
                for (double distance = width / 2 + 10; distance <= length - width / 2 - 10; distance += width + 10)
                {
                    if (plan.Lots.Count == plan.Options.IndustrialLotCount)
                    {
                        return;
                    }
                    double x = first.X + road.Instance.X + tangent.X * distance - tangent.Y * setback * side;
                    double y = first.Y + road.Instance.Y + tangent.Y * distance + tangent.X * setback * side;
                    bool horizontal = Math.Abs(tangent.X) > .5;
                    var bounds = new Rect(x - (horizontal ? width : depth) / 2, y - (horizontal ? depth : width) / 2, horizontal ? width : depth, horizontal ? depth : width);
                    if (occupied.Any(b => Overlaps(b, bounds)))
                    {
                        continue;
                    }
                    var lot = new IndustrialLotDefinition { Width = width, Depth = depth, FrontageStreetInstanceId = road.Instance.InstanceId, FrontageRoadName = street.Name };
                    plan.Lots.Add(new WorldModelInstance { Name = "Industrial lot " + (plan.Lots.Count + 1), ModelPath = IndustrialLotDocument.Encode(lot), SourceYUp = false, X = x, Y = y, RotationZ = horizontal ? 0 : 90 });
                    occupied.Add(bounds);
                }
            }
        }
        if (plan.Lots.Count != plan.Options.IndustrialLotCount)
        {
            throw new ArgumentException("There is insufficient street frontage for the requested industrial lots.");
        }
    }
    public static bool Overlaps(Rect a, Rect b)
    {
        return Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > .001 && Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > .001;
    }
}
