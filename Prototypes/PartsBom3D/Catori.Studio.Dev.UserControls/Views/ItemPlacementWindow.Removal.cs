using System.Text.Json;
using System.Windows;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ItemPlacementWindow
{
    private void RemoveSceneItem_Click(object sender, RoutedEventArgs e)
    {
        if ((contextCatalogEntry ?? PlacementCatalogListBox.SelectedItem) is not MasterPlacementCatalogEntry entry || applyPlacement == null)
        {
            return;
        }
        int removed = 0;
        try
        {
            foreach (var shelf in placementShelves)
            {
                PlaceableItemCollection? saved = string.IsNullOrWhiteSpace(shelf.ItemDataJson) ? null
                    : JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson);
                if (saved != null && ScenePlacementItemRemoval.Remove(saved, entry.Item.ItemDefinitionId))
                {
                    applyPlacement(shelf, saved);
                    removed++;
                }
                if (pendingPlacement.TryGetValue(shelf, out var pending))
                {
                    ScenePlacementItemRemoval.Remove(pending, entry.Item.ItemDefinitionId);
                    if (saved != null)
                    {
                        pending.GeneratedSceneItemIds = saved.GeneratedSceneItemIds.ToList();
                    }
                }
            }
            PlacementPreviewItems.ItemsSource = SceneShelfPlacementPlanner.Plan(placementShelves, pendingPlacement)
                .Where(pair => pendingPlacement.ContainsKey(pair.Key)).SelectMany(pair => pair.Value).ToList();
            ItemPlacementStatusText.Text = $"Removed {entry.Item.ItemName} from {removed} shelves and any pending previews in this scene.";
        }
        catch (Exception exception)
        {
            CancelPreview();
            ItemPlacementStatusText.Text = "Removal stopped: " + exception.Message;
        }
    }

}



