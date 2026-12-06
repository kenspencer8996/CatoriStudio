using System.Windows;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneHotspotSelection
{
    public static SceneGeometryViewModel? FindAt(IEnumerable<SceneGeometryViewModel> items, Point point)
    {
        return items.Where(item => item.MajorItemType == "Hotspot")
            .OrderByDescending(item => item.ZIndex)
            .FirstOrDefault(item => ScenePlacementTargetGeometry.Create(item).FillContains(point));
    }

    public static SceneGeometryViewModel Create(long viewId, long sceneId, IEnumerable<SceneGeometryViewModel> items)
    {
        var existing = items.ToList();
        int suffix = 1;
        while (existing.Any(item => string.Equals(item.ItemName, "Hotspot" + suffix, StringComparison.OrdinalIgnoreCase)))
        {
            suffix++;
        }
        var hotspot = new SceneGeometryViewModel
        {
            ViewId = viewId,
            SceneId = sceneId,
            ItemName = "Hotspot" + suffix,
            MajorItemType = "Hotspot",
            ItemType = "Polygon",
            IsVisible = true,
            ZIndex = existing.Select(item => item.ZIndex).DefaultIfEmpty(0).Max() + 1
        };
        SceneItemSessionDefaults.Apply(hotspot);
        return hotspot;
    }
}
