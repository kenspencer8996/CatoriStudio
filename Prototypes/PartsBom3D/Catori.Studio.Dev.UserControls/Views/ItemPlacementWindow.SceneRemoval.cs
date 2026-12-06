using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ItemPlacementWindow
{
    private void Scene_RightClick(object sender, MouseButtonEventArgs e)
    {
        RemovePlacedSceneItemMenuItem.Tag = null;
        if (applyPlacement == null)
        {
            return;
        }
        try
        {
            Point point = e.GetPosition(ItemPlacementSceneCanvas);
            var plans = SceneShelfPlacementPlanner.Plan(placementShelves, pendingPlacement);
            foreach (var pair in plans.Where(pair => pendingPlacement.ContainsKey(pair.Key)).Reverse())
            {
                for (int index = pair.Value.Count - 1; index >= 0; index--)
                {
                    if (ScenePlacementItemRemoval.Contains(pair.Value[index], point))
                    {
                        RemovePlacedSceneItemMenuItem.Tag = (pair.Key, index, true);
                        return;
                    }
                }
            }
            var placed = getPlacedItems?.Invoke().ToDictionary(item => item.SceneGeometryId);
            foreach (var shelf in placementShelves.Where(shelf => !pendingPlacement.ContainsKey(shelf)).Reverse())
            {
                if (string.IsNullOrWhiteSpace(shelf.ItemDataJson))
                {
                    continue;
                }
                var contents = JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson)!;
                var plan = ShelfPlacementGeometry.Plan(contents, shelf);
                for (int index = Math.Min(plan.Count, contents.GeneratedSceneItemIds.Count) - 1; index >= 0; index--)
                {
                    var placement = plan[index];
                    if (placed != null)
                    {
                        if (!placed.TryGetValue(contents.GeneratedSceneItemIds[index], out var product))
                        {
                            continue;
                        }
                        placement = new StoreContentPlacement(placement.Item,
                            new Rect(product.X, product.Y, product.Width, product.Height), product.RotationDegrees);
                    }
                    if (ScenePlacementItemRemoval.Contains(placement, point))
                    {
                        RemovePlacedSceneItemMenuItem.Tag = (shelf, index, false);
                        return;
                    }
                }
            }
        }
        catch (Exception exception)
        {
            ItemPlacementStatusText.Text = "Cannot select scene item: " + exception.Message;
        }
    }

    private void SceneItemContextMenu_Opening(object sender, ContextMenuEventArgs e)
    {
        e.Handled = RemovePlacedSceneItemMenuItem.Tag == null;
    }

    private void RemovePlacedSceneItem_Click(object sender, RoutedEventArgs e)
    {
        if (RemovePlacedSceneItemMenuItem.Tag is not ValueTuple<SceneGeometryViewModel, int, bool> target || applyPlacement == null)
        {
            return;
        }
        RemovePlacedSceneItemMenuItem.Tag = null;
        try
        {
            var shelf = target.Item1;
            var source = target.Item3 ? pendingPlacement[shelf]
                : JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson!)!;
            var contents = JsonSerializer.Deserialize<PlaceableItemCollection>(JsonSerializer.Serialize(source))!;
            ScenePlacementItemRemoval.RemoveCopy(contents, ShelfPlacementGeometry.Plan(contents, shelf), target.Item2);
            if (target.Item3)
            {
                pendingPlacement[shelf] = contents;
            }
            else
            {
                applyPlacement(shelf, contents);
            }
            PlacementPreviewItems.ItemsSource = SceneShelfPlacementPlanner.Plan(placementShelves, pendingPlacement)
                .Where(pair => pendingPlacement.ContainsKey(pair.Key)).SelectMany(pair => pair.Value).ToList();
            ItemPlacementStatusText.Text = target.Item3
                ? "Removed one copy from the preview. Apply placement to save."
                : "Removed one item from the scene.";
        }
        catch (Exception exception)
        {
            ItemPlacementStatusText.Text = "Removal stopped: " + exception.Message;
        }
    }
}
