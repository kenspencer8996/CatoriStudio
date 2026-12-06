using System.Windows;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ItemPlacementWindow
{
    private void EditSelectedSceneItems()
    {
        var selected = PlacementCatalogListBox.SelectedItems.Cast<MasterPlacementCatalogEntry>().Select(entry => entry.Item).ToArray();
        var ids = selected.Select(item => item.ItemDefinitionId).ToHashSet();
        var editor = new PlaceableItemBulkEditWindow(selected, store, "this scene only", changes =>
        {
            var edited = selected.Select(changes.Apply).ToArray();
            SceneItemBulkEditStore.Save(store, sceneId, edited);
        }) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            LoadCatalog();
            foreach (var entry in PlacementCatalogListBox.Items.Cast<MasterPlacementCatalogEntry>().Where(entry => ids.Contains(entry.Item.ItemDefinitionId)))
            {
                PlacementCatalogListBox.SelectedItems.Add(entry);
            }
            contextCatalogEntry = null;
            ItemPlacementStatusText.Text = $"Updated {ids.Count} items for this scene. New placements use these settings; existing placements and pending previews retain their properties.";
        }
    }
}
