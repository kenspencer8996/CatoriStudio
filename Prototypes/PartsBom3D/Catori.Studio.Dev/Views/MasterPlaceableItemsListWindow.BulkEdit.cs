using System.Windows;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Views;

namespace ViewDesignerTool.Views;

public partial class MasterPlaceableItemsListWindow
{
    private void EditSelectedItems()
    {
        var selected = MasterItemsGrid.SelectedItems.Cast<PlaceableItemEntity>().ToArray();
        var ids = selected.Select(item => item.ItemDefinitionId).ToHashSet();
        var editor = new PlaceableItemBulkEditWindow(selected, store, "master catalog", changes =>
        {
            var candidate = store.Load();
            if (candidate.Items.Count(item => ids.Contains(item.ItemDefinitionId)) != ids.Count)
            {
                throw new InvalidOperationException("A selected item was removed. Refresh the list before editing.");
            }
            candidate.Items = candidate.Items.Select(item => ids.Contains(item.ItemDefinitionId) ? changes.Apply(item) : item).ToList();
            store.Save(candidate);
            collection.Items = candidate.Items;
            collection.NextItemDefinitionId = candidate.NextItemDefinitionId;
        }) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            RefreshItems();
            foreach (var item in displayedItems.Where(item => ids.Contains(item.ItemDefinitionId)))
            {
                MasterItemsGrid.SelectedItems.Add(item);
            }
            MasterItemsStatusText.Text = $"Updated {ids.Count} master items. Only checked fields were changed.";
            contextMasterItem = null;
        }
    }
}
