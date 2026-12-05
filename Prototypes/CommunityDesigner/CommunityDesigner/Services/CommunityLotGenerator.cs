using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityLotGenerator
{
    public static void Generate(CommunityGenerationPlan plan)
    {
        Generate(plan, null);
    }
    public static void Generate(CommunityGenerationPlan plan, IReadOnlyCollection<Rect>? existingBounds)
    {
        var occupied = plan.Streets.Select(s => s.Footprint).ToList();
        if (existingBounds is not null)
        {
            occupied.AddRange(existingBounds);
        }
        int industrial = 0;
        int residential = 0;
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
                    double x = first.X + road.Instance.X + tangent.X * distance - tangent.Y * setback * side;
                    double y = first.Y + road.Instance.Y + tangent.Y * distance + tangent.X * setback * side;
                    double sizeX = Math.Abs(tangent.X) * width + Math.Abs(tangent.Y) * depth;
                    double sizeY = Math.Abs(tangent.Y) * width + Math.Abs(tangent.X) * depth;
                    var bounds = new Rect(x - sizeX / 2, y - sizeY / 2, sizeX, sizeY);
                    if (occupied.Any(b => Overlaps(b, bounds)))
                    {
                        continue;
                    }
                    bool isIndustrial = industrial < plan.Options.IndustrialLotCount;
                    var type = isIndustrial ? LotType.Industrial : LotType.Residential;
                    int number = isIndustrial ? ++industrial : ++residential;
                    var lot = new IndustrialLotDefinition
                    {
                        LotType = type,
                        Width = width,
                        Depth = depth,
                        Color = isIndustrial ? "#B39B72" : "#A9C992",
                        FrontageStreetInstanceId = road.Instance.InstanceId,
                        FrontageRoadName = street.Name
                    };
                    plan.Lots.Add(new WorldModelInstance
                    {
                        Name = type + " lot " + number,
                        ModelPath = IndustrialLotDocument.Encode(lot),
                        SourceYUp = false,
                        X = x,
                        Y = y,
                        RotationZ = Math.Atan2(tangent.Y, tangent.X) * 180 / Math.PI
                    });
                    occupied.Add(bounds);
                }
            }
        }
        if (industrial != plan.Options.IndustrialLotCount)
        {
            throw new ArgumentException("There is insufficient street frontage for the requested industrial lots.");
        }
    }
    public static bool Overlaps(Rect a, Rect b)
    {
        return Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > .001 && Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top) > .001;
    }
}
