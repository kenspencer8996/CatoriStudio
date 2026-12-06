using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ItemPlacementWindow
{
    private MasterPlacementCatalogEntry? contextCatalogEntry;

    private void Catalog_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        var row = ItemsControl.ContainerFromElement(PlacementCatalogListBox, e.OriginalSource as DependencyObject) as ListBoxItem;
        if (row == null || sceneId <= 0)
        {
            return;
        }
        if (!row.IsSelected)
        {
            PlacementCatalogListBox.SelectedItem = row.DataContext;
        }
        contextCatalogEntry = row.DataContext as MasterPlacementCatalogEntry;
        e.Handled = true;
        EditSceneItemProperties_Click(sender, e);
    }

    private void Catalog_RightClick(object sender, MouseButtonEventArgs e)
    {
        var row = ItemsControl.ContainerFromElement(PlacementCatalogListBox, e.OriginalSource as DependencyObject) as ListBoxItem;
        contextCatalogEntry = row?.DataContext as MasterPlacementCatalogEntry;
        EditSceneItemPropertiesMenuItem.IsEnabled = row != null && sceneId > 0;
        EditSceneItemPropertiesMenuItem.Header = PlacementCatalogListBox.SelectedItems.Count > 1
            ? "Edit selected items for this scene…" : "Edit properties for this scene…";
        RemoveSceneItemMenuItem.IsEnabled = row != null && applyPlacement != null;
        if (row != null)
        {
            if (!row.IsSelected)
            {
                PlacementCatalogListBox.SelectedItem = row.DataContext;
            }
            row.Focus();
        }
    }

    private void EditSceneItemProperties_Click(object sender, RoutedEventArgs e)
    {
        if (sceneId > 0 && PlacementCatalogListBox.SelectedItems.Count > 1)
        {
            EditSelectedSceneItems();
            return;
        }
        var entry = contextCatalogEntry ?? PlacementCatalogListBox.SelectedItem as MasterPlacementCatalogEntry;
        if (entry == null || sceneId <= 0)
        {
            return;
        }
        var editor = new SceneItemPropertiesWindow(entry.Item, ItemPlacementSceneTitle.Content.ToString()!,
            item => SceneItemPropertiesStore.Save(store, sceneId, item), store) { Owner = this };
        if (editor.ShowDialog() == true)
        {
            LoadCatalog();
            ItemPlacementStatusText.Text = "Scene properties saved. New placements use these settings; existing placements and pending previews keep their properties.";
        }
    }
}


