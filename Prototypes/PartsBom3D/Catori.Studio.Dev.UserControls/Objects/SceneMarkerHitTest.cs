using System.Windows;
using System.Windows.Media;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneMarkerHitTest
{
    public static SceneGeometryViewModel? FindAt(IEnumerable<SceneGeometryViewModel> items, Point point)
    {
        var outline = new Pen(Brushes.Transparent, 8);
        foreach (var item in items.Reverse().Where(item => item.MajorItemType is "Hotspot" or "ArrivalPoint").OrderByDescending(item => item.ZIndex))
        {
            Geometry shape = ScenePlacementTargetGeometry.Create(item);
            if (shape.FillContains(point) || shape.StrokeContains(outline, point))
            {
                return item;
            }
        }
        return null;
    }
}
