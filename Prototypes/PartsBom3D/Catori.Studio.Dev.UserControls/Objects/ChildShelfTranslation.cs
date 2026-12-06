using System.Text.Json;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class ChildShelfTranslation
{
    public static void Apply(SceneGeometryEntity shelf, IReadOnlyList<SceneGeometryEntity> scene, double dx, double dy)
    {
        if (!double.IsFinite(dx) || !double.IsFinite(dy))
        {
            throw new ArgumentException("Movement must have finite coordinates.");
        }
        var ids = new HashSet<long> { shelf.SceneGeometryId };
        if (shelf.MajorItemType is "Shelf" or "Table" or "Rack" && !string.IsNullOrWhiteSpace(shelf.ItemDataJson))
        {
            var contents = JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson);
            ids.UnionWith(contents?.GeneratedSceneItemIds ?? []);
        }
        foreach (var item in scene.Where(item => ids.Contains(item.SceneGeometryId)))
        {
            item.X += dx;
            item.Y += dy;
            foreach (var point in item.CurrentPoints)
            {
                point.X += dx;
                point.Y += dy;
            }
        }
    }
}
