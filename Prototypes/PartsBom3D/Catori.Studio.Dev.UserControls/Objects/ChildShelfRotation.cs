using System.Text.Json;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class ChildShelfRotation
{
    public static void Apply(SceneGeometryEntity shelf, IReadOnlyList<SceneGeometryEntity> scene, double angle)
    {
        if (!double.IsFinite(angle))
        {
            throw new ArgumentException("The child angle must be finite.");
        }
        var points = shelf.CurrentPoints.Select(p => (p.X, p.Y)).Distinct().ToList();
        double cx = points.Count >= 2 ? points.Average(p => p.X) : shelf.X + shelf.Width / 2;
        double cy = points.Count >= 2 ? points.Average(p => p.Y) : shelf.Y + shelf.Height / 2;
        double delta = angle - shelf.RotationDegrees;
        double radians = (delta % 360) * Math.PI / 180;
        double cos = Math.Cos(radians);
        double sin = Math.Sin(radians);
        var ids = new HashSet<long> { shelf.SceneGeometryId };
        if (shelf.MajorItemType is "Shelf" or "Table" or "Rack" && !string.IsNullOrWhiteSpace(shelf.ItemDataJson))
        {
            var collection = JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson);
            ids.UnionWith(collection?.GeneratedSceneItemIds ?? []);
        }
        foreach (var item in scene.Where(item => ids.Contains(item.SceneGeometryId)))
        {
            double dx = item.X + item.Width / 2 - cx;
            double dy = item.Y + item.Height / 2 - cy;
            item.X = cx + dx * cos - dy * sin - item.Width / 2;
            item.Y = cy + dx * sin + dy * cos - item.Height / 2;
            item.RotationDegrees += delta;
            foreach (var point in item.CurrentPoints)
            {
                dx = point.X - cx;
                dy = point.Y - cy;
                point.X = cx + dx * cos - dy * sin;
                point.Y = cy + dx * sin + dy * cos;
            }
        }
        shelf.RotationDegrees = angle;
    }
}
