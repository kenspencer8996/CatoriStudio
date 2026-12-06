using System.Windows;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StoreDestinationBounds
{
    public static SceneGeometryViewModel? FindAt(IEnumerable<SceneGeometryViewModel> items, Point point)
    {
        return items
            .Where(item => item.IsVisible != false && item.MajorItemType is "Shelf" or "Table" or "Rack"
                && (string.Equals(item.ItemType, "Rectangle", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.ItemType, "Polygon", StringComparison.OrdinalIgnoreCase)))
            .Select(item => new { Item = item, Bounds = Get(item) })
            .Where(candidate => !candidate.Bounds.IsEmpty && ScenePlacementTargetGeometry.Create(candidate.Item).FillContains(point))
            .OrderBy(candidate => candidate.Bounds.Width * candidate.Bounds.Height)
            .Select(candidate => candidate.Item)
            .FirstOrDefault();
    }

    public static Rect Get(SceneGeometryViewModel item)
    {
        if (item.CurrentPoints.Count >= 2)
        {
            double left = item.CurrentPoints.Min(point => point.X);
            double top = item.CurrentPoints.Min(point => point.Y);
            double right = item.CurrentPoints.Max(point => point.X);
            double bottom = item.CurrentPoints.Max(point => point.Y);
            if (right > left && bottom > top)
            {
                return new Rect(left, top, right - left, bottom - top);
            }
        }
        return item.Width > 0 && item.Height > 0
            ? new Rect(item.X, item.Y, item.Width, item.Height) : Rect.Empty;
    }
}



