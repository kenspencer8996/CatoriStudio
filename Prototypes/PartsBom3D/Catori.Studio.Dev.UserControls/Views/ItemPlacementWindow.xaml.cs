using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ItemPlacementWindow : Window
{
    private readonly MasterPlaceableItemsStore store;
    private ICollectionView? catalogView;
    private int catalogCount;
    private readonly long sceneId;
    private readonly Func<IEnumerable<ViewDesignerUserControls.ViewModels.SceneGeometryViewModel>>? getPlacedItems;

    public ItemPlacementWindow(FrameworkElement sceneVisual, string sceneName, MasterPlaceableItemsStore? store = null,
        IEnumerable<Catori.Studio.Dev.Data.Entities.SceneContainerEntity>? containers = null,
        IEnumerable<ViewDesignerUserControls.ViewModels.SceneGeometryViewModel>? shelves = null,
        Action<ViewDesignerUserControls.ViewModels.SceneGeometryViewModel, Catori.Studio.Dev.Data.Entities.PlaceableItemCollection>? apply = null, long sceneId = 0,
        Func<IEnumerable<ViewDesignerUserControls.ViewModels.SceneGeometryViewModel>>? getPlacedItems = null)
    {
        this.store = store ?? new MasterPlaceableItemsStore();
        this.sceneId = sceneId;
        this.getPlacedItems = getPlacedItems;
        InitializeComponent();
        ItemPlacementSceneTitle.Content = "Item Placement — " + sceneName;
        ItemPlacementSceneCanvas.Width = sceneVisual.ActualWidth > 0 ? sceneVisual.ActualWidth : 1920;
        ItemPlacementSceneCanvas.Height = sceneVisual.ActualHeight > 0 ? sceneVisual.ActualHeight : 1080;
        ItemPlacementScenePreview.Fill = new VisualBrush(sceneVisual) { Stretch = Stretch.Fill };
        InitializeTargets(containers, shelves, apply);
        Closed += Window_Closed;
        LoadCatalog();
    }

    private void LoadCatalog()
    {
        try
        {
            var entries = new List<MasterPlacementCatalogEntry>();
            int missingImages = 0;
            foreach (var catalogItem in store.Load().Items.OrderBy(item => item.ItemName))
            {
                var item = SceneItemPropertiesStore.Load(this.store, sceneId, catalogItem);
                BitmapImage? thumbnail = null;
                string status = "";
                try
                {
                    using var stream = File.OpenRead(store.ResolvePath(item.ImagePath));
                    thumbnail = new BitmapImage();
                    thumbnail.BeginInit();
                    thumbnail.CacheOption = BitmapCacheOption.OnLoad;
                    thumbnail.DecodePixelWidth = 96;
                    thumbnail.StreamSource = stream;
                    thumbnail.EndInit();
                    thumbnail.Freeze();
                }
                catch (Exception exception)
                {
                    thumbnail = null;
                    status = "Image unavailable";
                    missingImages++;
                    CodeGenCommon.LogFailure("Load placement catalog image: " + item.ImagePath, exception);
                }
                entries.Add(new MasterPlacementCatalogEntry(item, thumbnail, status));
            }
            catalogCount = entries.Count;
            catalogView = CollectionViewSource.GetDefaultView(entries);
            catalogView.Filter = MatchesFilter;
            PlacementCatalogListBox.ItemsSource = catalogView;
            UpdateCount();
            ItemPlacementStatusText.Text = missingImages > 0
                ? $"{missingImages} images could not be loaded. Errors were logged."
                : catalogCount == 0 ? "The master catalog is empty. Add items using Master Placeable Items in Studio."
                : "Browse the master items on the left. Shelf and container design remains in the scene designer.";
        }
        catch (Exception exception)
        {
            CodeGenCommon.LogFailure("Load item placement master catalog", exception);
            ItemPlacementStatusText.Text = "Unable to load master catalog: " + exception.Message;
        }
    }

    private bool MatchesFilter(object entry)
    {
        var item = ((MasterPlacementCatalogEntry)entry).Item;
        string filter = PlacementCatalogFilterBox.Text.Trim();
        return fieldFilter.Matches(item) && (item.ItemName.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || (item.Description ?? "").Contains(filter, StringComparison.OrdinalIgnoreCase)
            || (item.ItemType ?? "").Contains(filter, StringComparison.OrdinalIgnoreCase)
            || (item.Tags ?? "").Contains(filter, StringComparison.OrdinalIgnoreCase));
    }

    private void UpdateCount()
    {
        PlacementCatalogCountText.Text = $"{PlacementCatalogListBox.Items.Count} of {catalogCount} items";
    }

    private void Filter_Changed(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (catalogView != null)
        {
            catalogView.Refresh();
            UpdateCount();
        }
    }

    private void ClearFilter_Click(object sender, RoutedEventArgs e)
    {
        fieldFilter = new PlacementItemFilter();
        PlacementCatalogFilterBox.Clear();
        RefreshFieldFilter();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadCatalog();
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        ItemPlacementScenePreview.Fill = null;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}


