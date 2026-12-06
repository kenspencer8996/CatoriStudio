using System.Text.Json;
using System.Windows;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneShelfPlacementPlanner
{
    public static Dictionary<SceneGeometryViewModel, List<StoreContentPlacement>> Plan(
        IEnumerable<SceneGeometryViewModel> shelves,
        IReadOnlyDictionary<SceneGeometryViewModel, PlaceableItemCollection>? pending = null)
    {
        var contents = new Dictionary<SceneGeometryViewModel, PlaceableItemCollection>();
        foreach (var shelf in shelves)
        {
            var collection = pending != null && pending.TryGetValue(shelf, out var preview) ? preview
                : string.IsNullOrWhiteSpace(shelf.ItemDataJson) ? null
                : JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson);
            if (collection?.UseShelfLineLayout == true)
            {
                contents.Add(shelf, collection);
            }
        }
        var calculated = contents.ToDictionary(pair => pair.Key,
            pair => ShelfPlacementGeometry.Plan(pair.Value, pair.Key));
        var sizes = calculated.Values.SelectMany(plan => plan)
            .Where(placement => !string.IsNullOrWhiteSpace(placement.Item.ItemType))
            .GroupBy(placement => placement.Item.ItemType.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key,
                group => new Size(group.Min(placement => placement.Bounds.Width), group.Min(placement => placement.Bounds.Height)),
                StringComparer.OrdinalIgnoreCase);
        return contents.ToDictionary(pair => pair.Key,
            pair => ShelfPlacementGeometry.Plan(pair.Value, pair.Key, sizes));
    }
}
