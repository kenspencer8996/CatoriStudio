using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace ViewDesignerTool.Views;

public partial class MasterPlaceableItemsListWindow : Window
{
    private readonly MasterPlaceableItemsStore store;
    private readonly MasterPlaceableItemsCollection collection;
    private readonly ObservableCollection<PlaceableItemEntity> displayedItems = new();
    private PlaceableItemEntity? contextMasterItem;

    public MasterPlaceableItemsListWindow(MasterPlaceableItemsStore store)
    {
        this.store = store;
        collection = store.Load();
        InitializeComponent();
        MasterItemsGrid.ItemsSource = displayedItems;
        MasterItemsStorageText.Text = "Catalog: " + store.FilePath;
        RefreshItems();
    }

    private void RefreshItems()
    {
        string search = MasterItemsSearchBox.Text.Trim();
        displayedItems.Clear();
        foreach (var item in collection.Items.Where(item =>
            item.ItemName.Contains(search, StringComparison.OrdinalIgnoreCase)
            || (item.Description ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)
            || (item.ItemType ?? "").Contains(search, StringComparison.OrdinalIgnoreCase)
            || (item.Tags ?? "").Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(item => item.ItemName))
        {
            displayedItems.Add(item);
        }
        MasterItemsStatusText.Text = $"{collection.Items.Count} master items. Changes are saved when you save an item or delete it.";
    }

    private void Search_Changed(object sender, TextChangedEventArgs e)
    {
        if (MasterItemsGrid != null)
        {
            RefreshItems();
        }
    }

    private void Selection_Changed(object sender, SelectionChangedEventArgs e)
    {
        contextMasterItem = null;
        EditMasterItemButton.IsEnabled = MasterItemsGrid.SelectedItem is PlaceableItemEntity;
        DeleteMasterItemButton.IsEnabled = EditMasterItemButton.IsEnabled;
    }

    private void Grid_RightClick(object sender, MouseButtonEventArgs e)
    {
        var row = ItemsControl.ContainerFromElement(MasterItemsGrid, e.OriginalSource as DependencyObject) as DataGridRow;
        if (row != null && !row.IsSelected)
        {
            MasterItemsGrid.SelectedItem = row.Item;
        }
        contextMasterItem = row?.Item as PlaceableItemEntity;
        if (row != null)
        {
            row.Focus();
        }
    }

    private void GridContextMenu_Opened(object sender, RoutedEventArgs e)
    {
        RemoveMasterItemMenuItem.IsEnabled = MasterItemsGrid.SelectedItem is PlaceableItemEntity;
        EditMasterItemMenuItem.IsEnabled = contextMasterItem != null;
    }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        EditItem(new PlaceableItemEntity { ItemDefinitionId = collection.NextItemDefinitionId }, true);
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (MasterItemsGrid.SelectedItems.Count > 1)
        {
            EditSelectedItems();
            return;
        }
        if ((contextMasterItem ?? MasterItemsGrid.SelectedItem) is PlaceableItemEntity item)
        {
            EditItem(MasterPlaceableItemsStore.CopyItem(item), false);
        }
    }

    private void Grid_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(MasterItemsGrid, e.OriginalSource as DependencyObject) is DataGridRow row)
        {
            contextMasterItem = row.Item as PlaceableItemEntity;
            Edit_Click(sender, e);
        }
    }

    private void EditItem(PlaceableItemEntity item, bool isNew)
    {
        var selectedIds = MasterItemsGrid.SelectedItems.Cast<PlaceableItemEntity>().Select(selected => selected.ItemDefinitionId).ToHashSet();
        var editor = new MasterPlaceableItemEditWindow(item, store, edited =>
        {
            var candidate = store.Load();
            if (isNew)
            {
                edited.ItemDefinitionId = candidate.NextItemDefinitionId;
                candidate.NextItemDefinitionId = checked(candidate.NextItemDefinitionId + 1);
            }
            candidate.Items.RemoveAll(existing => existing.ItemDefinitionId == edited.ItemDefinitionId);
            candidate.Items.Add(edited);
            store.Save(candidate);
            collection.Items = candidate.Items;
            collection.NextItemDefinitionId = candidate.NextItemDefinitionId;
        }) { Owner = this };
        editor.ShowDialog();
        // Folder imports persist independently of Save/Cancel for the current item.
        var loaded = store.Load();
        collection.Items = loaded.Items;
        collection.NextItemDefinitionId = loaded.NextItemDefinitionId;
        RefreshItems();
        foreach (var selected in displayedItems.Where(selected => selectedIds.Contains(selected.ItemDefinitionId)))
        {
            MasterItemsGrid.SelectedItems.Add(selected);
        }
        contextMasterItem = null;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if ((contextMasterItem ?? MasterItemsGrid.SelectedItem) is not PlaceableItemEntity item)
        {
            return;
        }
        if (MessageBox.Show(this, $"Delete '{item.ItemName}' from the master catalog?", "Delete master item",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
        {
            return;
        }
        try
        {
            var candidate = new MasterPlaceableItemsCollection
            {
                NextItemDefinitionId = collection.NextItemDefinitionId,
                Items = collection.Items.Where(existing => existing.ItemDefinitionId != item.ItemDefinitionId).ToList()
            };
            store.Save(candidate);
            collection.Items = candidate.Items;
            RefreshItems();
        }
        catch (Exception exception)
        {
            StudioFileLogger.WriteException("Delete master placeable item", exception);
            MasterItemsStatusText.Text = "Unable to save deletion: " + exception.Message;
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}



