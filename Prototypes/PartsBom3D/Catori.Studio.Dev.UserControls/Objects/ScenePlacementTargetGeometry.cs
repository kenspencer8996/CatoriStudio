using System.Windows;
using System.Windows.Media;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class ScenePlacementTargetGeometry
{
    public static Geometry Create(SceneGeometryViewModel item)
    {
        if (item.CurrentPoints.Count >= 3)
        {
            // Authored points are already in scene coordinates, including saved rotation.
            var shape = new StreamGeometry();
            using (var context = shape.Open())
            {
                var points = item.CurrentPoints.Select(point => new Point(point.X, point.Y)).ToList();
                context.BeginFigure(points[0], true, true);
                context.PolyLineTo(points.Skip(1).ToList(), true, false);
            }
            shape.Freeze();
            return shape;
        }
        Rect bounds = ShelfPlacementGeometry.Region(item);
        if (bounds.IsEmpty)
        {
            return Geometry.Empty;
        }
        return new RectangleGeometry(bounds) { Transform = ShelfPlacementGeometry.Rotation(item) };
    }
}
