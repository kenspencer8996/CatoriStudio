using System.Windows;
using System.Windows.Media;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class ShelfPlacementGeometry
{
    public static RotateTransform Rotation(SceneGeometryViewModel shelf)
    {
        var points = shelf.CurrentPoints.Select(p => new Point(p.X, p.Y)).Distinct().ToList();
        Point center = points.Count >= 2 ? new Point(points.Average(p => p.X), points.Average(p => p.Y))
            : new Point(shelf.X + shelf.Width / 2, shelf.Y + shelf.Height / 2);
        return new RotateTransform(shelf.RotationDegrees, center.X, center.Y);
    }

    public static Rect Region(SceneGeometryViewModel shelf)
    {
        if (shelf.CurrentPoints.Count < 2)
        {
            return shelf.Width > 0 && shelf.Height > 0 ? new Rect(shelf.X, shelf.Y, shelf.Width, shelf.Height) : Rect.Empty;
        }
        var inverse = Rotation(shelf).Inverse;
        var points = shelf.CurrentPoints.Select(p => inverse.Transform(new Point(p.X, p.Y))).ToList();
        return new Rect(new Point(points.Min(p => p.X), points.Min(p => p.Y)), new Point(points.Max(p => p.X), points.Max(p => p.Y)));
    }

    public static List<StoreContentPlacement> Plan(PlaceableItemCollection collection, SceneGeometryViewModel shelf,
        IReadOnlyDictionary<string, Size>? itemTypeSizes = null)
    {
        var rotation = Rotation(shelf);
        var region = Region(shelf);
        var points = shelf.CurrentPoints.Select(p => rotation.Inverse.Transform(new Point(p.X, p.Y))).Distinct().ToList();
        return StoreContentPlanner.Plan(collection, region).Select(placement =>
        {
            var bounds = placement.Bounds;
            double rowOffset = region.Bottom - 6 - bounds.Bottom;
            string itemType = placement.Item.ItemType?.Trim() ?? "";
            if (placement.Item.ShelfWidth <= 0 && placement.Item.ShelfHeight <= 0
                && collection.UseShelfLineLayout && itemType.Length > 0
                && itemTypeSizes != null && itemTypeSizes.TryGetValue(itemType, out Size size))
            {
                bounds = new Rect(bounds.X + (bounds.Width - size.Width) / 2,
                    bounds.Bottom - size.Height, size.Width, size.Height);
            }
            if (collection.UseShelfLineLayout && points.Count >= 3)
            {
                var samples = points.Where(point => point.X > bounds.Left && point.X < bounds.Right)
                    .Select(point => point.X).Append(bounds.Left).Append(bounds.Right);
                double baseline = samples.Min(x => LowerEdge(points, x));
                bounds.Y = baseline - 6 - rowOffset - bounds.Height;
            }
            Point center = rotation.Transform(new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
            return new StoreContentPlacement(placement.Item,
                new Rect(center.X - bounds.Width / 2, center.Y - bounds.Height / 2, bounds.Width, bounds.Height), shelf.RotationDegrees);
        }).ToList();
    }

    private static double LowerEdge(IReadOnlyList<Point> points, double x)
    {
        var intersections = new List<double>();
        for (int index = 0; index < points.Count; index++)
        {
            Point start = points[index];
            Point end = points[(index + 1) % points.Count];
            if (x < Math.Min(start.X, end.X) || x > Math.Max(start.X, end.X))
            {
                continue;
            }
            if (Math.Abs(end.X - start.X) < .000001)
            {
                intersections.Add(Math.Max(start.Y, end.Y));
                continue;
            }
            intersections.Add(start.Y + (x - start.X) / (end.X - start.X) * (end.Y - start.Y));
        }
        if (intersections.Count == 0)
        {
            throw new InvalidOperationException("The shelf polygon does not support the product's width.");
        }
        return intersections.Max();
    }
}
