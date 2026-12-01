using System.Text.Json;
using System.Windows;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneShelfProductLayout
{
    public static List<(SceneGeometryViewModel Product, Rect Bounds, double Rotation)> Plan(
        IEnumerable<SceneGeometryViewModel> shelves, IEnumerable<SceneGeometryViewModel> products)
    {
        var shelfList = shelves.ToList();
        var plans = SceneShelfPlacementPlanner.Plan(shelfList);
        var existing = products.ToDictionary(product => product.SceneGeometryId);
        var updates = new List<(SceneGeometryViewModel Product, Rect Bounds, double Rotation)>();
        foreach (var shelf in shelfList)
        {
            if (string.IsNullOrWhiteSpace(shelf.ItemDataJson))
            {
                continue;
            }
            var contents = JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson);
            if (contents == null || !contents.UseShelfLineLayout || contents.GeneratedSceneItemIds.Count == 0)
            {
                continue;
            }
            var plan = plans[shelf];
            if (plan.Count != contents.GeneratedSceneItemIds.Count)
            {
                throw new InvalidOperationException($"Shelf '{shelf.ItemName}' has stock that no longer matches its contents. Reapply that shelf's contents.");
            }
            for (int index = 0; index < plan.Count; index++)
            {
                // A separately deleted product must not stop placement on another shelf.
                if (existing.TryGetValue(contents.GeneratedSceneItemIds[index], out var product))
                {
                    updates.Add((product, plan[index].Bounds, plan[index].RotationDegrees));
                }
            }
        }
        return updates;
    }
}
