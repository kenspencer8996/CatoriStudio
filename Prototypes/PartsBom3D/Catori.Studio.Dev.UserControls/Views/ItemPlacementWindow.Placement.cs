using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class ItemPlacementWindow
{
    private List<SceneContainerEntity> placementContainers = [];
    private List<SceneGeometryViewModel> placementShelves = [];
    private readonly SceneGeometryViewModel allShelves = new() { ItemName = "All shelves" };
    private readonly SceneContainerEntity standaloneContainer = new() { Name = "Unassigned shelves", SceneContainerId = -1 };
    private Action<SceneGeometryViewModel, PlaceableItemCollection>? applyPlacement;
    private readonly Dictionary<SceneGeometryViewModel, PlaceableItemCollection> pendingPlacement = [];
    private Point catalogDragStart;

    private void InitializeTargets(IEnumerable<SceneContainerEntity>? containers,
        IEnumerable<SceneGeometryViewModel>? shelves, Action<SceneGeometryViewModel, PlaceableItemCollection>? apply)
    {
        placementContainers = containers?.ToList() ?? [];
        placementShelves = shelves?.Where(item => !StoreDestinationBounds.Get(item).IsEmpty).ToList() ?? [];
        applyPlacement = apply;
        if (placementShelves.Any(item => item.SceneContainerId == null))
        {
            placementContainers.Add(standaloneContainer);
        }
        PlacementContainerComboBox.ItemsSource = placementContainers;
        PlacementContainerComboBox.SelectedIndex = -1;
        PlacementShelfComboBox.SelectedIndex = -1;
    }

    private List<SceneGeometryViewModel> TargetShelves()
    {
        if (PlacementShelfComboBox.SelectedItem is SceneGeometryViewModel shelf && shelf != allShelves)
        {
            return [shelf];
        }
        return ContainerShelves();
    }

    private List<SceneGeometryViewModel> ContainerShelves()
    {
        var container = PlacementContainerComboBox.SelectedItem as SceneContainerEntity;
        if (container == null)
        {
            return [];
        }
        return placementShelves.Where(item => container == standaloneContainer
            ? item.SceneContainerId == null : item.SceneContainerId == container?.SceneContainerId)
            .OrderBy(item => StoreDestinationBounds.Get(item).Top)
            .ThenBy(item => StoreDestinationBounds.Get(item).Left).ToList();
    }

    private void Container_Changed(object sender, SelectionChangedEventArgs e)
    {
        PlacementShelfComboBox.ItemsSource = new[] { allShelves }.Concat(ContainerShelves()).ToList();
        PlacementShelfComboBox.SelectedItem = PlacementContainerComboBox.SelectedItem == null ? null : allShelves;
        UpdateTargetHighlight();
    }

    private void Shelf_Changed(object sender, SelectionChangedEventArgs e)
    {
        UpdateTargetHighlight();
    }

    private void UpdateTargetHighlight()
    {
        System.Windows.Media.Geometry shape = System.Windows.Media.Geometry.Empty;
        if (PlacementShelfComboBox.SelectedItem is SceneGeometryViewModel shelf && shelf != allShelves)
        {
            shape = ScenePlacementTargetGeometry.Create(shelf);
        }
        else if (PlacementContainerComboBox.SelectedItem is SceneContainerEntity container && container != standaloneContainer
            && container.Width > 0 && container.Height > 0)
        {
            var bounds = new Rect(container.X, container.Y, container.Width, container.Height);
            shape = new System.Windows.Media.RectangleGeometry(bounds)
            {
                Transform = new System.Windows.Media.RotateTransform(container.RotationDegrees, bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2)
            };
        }
        PlacementTargetHighlight.Data = shape;
        PlacementTargetHighlight.Visibility = shape.Bounds.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
    }
    private void Scene_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Point point = e.GetPosition(ItemPlacementSceneCanvas);
        if (PlacementPreviewItems.Items.Cast<StoreContentPlacement>().Any(item => item.Bounds.Contains(point)))
        {
            e.Handled = true;
            return;
        }
        SelectTargetAt(point);
    }

    private bool SelectTargetAt(Point point)
    {
        var shelf = StoreDestinationBounds.FindAt(placementShelves, point);
        var container = shelf == null
            ? placementContainers.Where(item => item.Width > 0 && item.Height > 0 && new Rect(item.X, item.Y, item.Width, item.Height).Contains(new System.Windows.Media.RotateTransform(item.RotationDegrees, item.X + item.Width / 2, item.Y + item.Height / 2).Inverse.Transform(point)))
                .OrderBy(item => item.Width * item.Height).FirstOrDefault()
            : placementContainers.FirstOrDefault(item => item.SceneContainerId == shelf.SceneContainerId) ?? standaloneContainer;
        if (container == null)
        {
            return false;
        }
        PlacementContainerComboBox.SelectedItem = container;
        PlacementShelfComboBox.SelectedItem = shelf ?? allShelves;
        return true;
    }

    private void Catalog_MouseDown(object sender, MouseButtonEventArgs e)
    {
        catalogDragStart = e.GetPosition(PlacementCatalogListBox);
        var row = ItemsControl.ContainerFromElement(PlacementCatalogListBox, e.OriginalSource as DependencyObject) as ListBoxItem;
        if (row?.IsSelected == true && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
        }
    }

    private void Catalog_MouseMove(object sender, MouseEventArgs e)
    {
        Point point = e.GetPosition(PlacementCatalogListBox);
        if (e.LeftButton != MouseButtonState.Pressed
            || Math.Abs(point.X - catalogDragStart.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(point.Y - catalogDragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        var entries = PlacementCatalogListBox.Items.Cast<MasterPlacementCatalogEntry>()
            .Where(item => PlacementCatalogListBox.SelectedItems.Contains(item)).ToArray();
        if (entries.Length > 0)
        {
            DragDrop.DoDragDrop(PlacementCatalogListBox, new DataObject("MasterPlacementItems", entries), DragDropEffects.Copy);
        }
    }

    private void Scene_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent("MasterPlacementItems") && TargetShelves().Count > 0
            ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Scene_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.Data.GetData("MasterPlacementItems") is not MasterPlacementCatalogEntry[] entries)
        {
            return;
        }
        if (PlacementShelfComboBox.SelectedItem != allShelves || TargetShelves().Count == 0)
        {
            SelectTargetAt(e.GetPosition(ItemPlacementSceneCanvas));
        }
        PreviewPlacement(entries.Select(entry => entry.Item));
    }

    public void PreviewPlacement(IEnumerable<PlaceableItemEntity> items)
    {
        var previous = pendingPlacement.ToDictionary(pair => pair.Key, pair => JsonSerializer.Serialize(pair.Value));
        try
        {
            var targets = TargetShelves();
            if (targets.Count == 0 || applyPlacement == null)
            {
                throw new InvalidOperationException("Select a container with drawn shelves or an individual shelf first.");
            }
            int index = 0;
            var copies = new List<PlaceableItemEntity>();
            foreach (var source in items)
            {
                if (source.Quantity < 1 || source.Quantity > 100 || copies.Count + source.Quantity > 100)
                {
                    throw new ArgumentException("Drop between 1 and 100 copies at a time.");
                }
                for (int copyIndex = 0; copyIndex < source.Quantity; copyIndex++)
                {
                    var copy = MasterPlaceableItemsStore.CopyItem(source);
                    copy.Quantity = 1;
                    copies.Add(copy);
                }
            }
            foreach (var source in copies)
            {
                var target = targets.OrderBy(shelf => pendingPlacement.TryGetValue(shelf, out var pending)
                    ? pending.Items.Sum(item => item.Quantity)
                    : string.IsNullOrWhiteSpace(shelf.ItemDataJson) ? 0
                    : JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson)!.Items.Sum(item => item.Quantity)).First();
                if (!pendingPlacement.TryGetValue(target, out var collection))
                {
                    collection = string.IsNullOrWhiteSpace(target.ItemDataJson) ? new PlaceableItemCollection()
                        : JsonSerializer.Deserialize<PlaceableItemCollection>(target.ItemDataJson)
                            ?? throw new InvalidDataException("Shelf contents are invalid.");
                    collection.Mode = ModeType.Fixed;
                    collection.UseShelfLineLayout = true;
                    collection.SceneId = checked((int)(target.SceneId ?? 0));
                    collection.DestinationId = target.SceneGeometryId;
                    collection.DestinationType = "Shelf";
                    pendingPlacement.Add(target, collection);
                }
                collection.Mode = ModeType.Fixed;
                var item = MasterPlacementItemResolver.Resolve(source, store, false);
                item.Quantity = source.Quantity;
                item.PlacementOrder = collection.Items.Count;
                collection.Items.Add(item);
                index++;
            }
            foreach (var collection in pendingPlacement.Values)
            {
                collection.Items = collection.Items.Select(item => MasterPlacementItemResolver.Resolve(item, store, false)).ToList();
            }
            var preview = SceneShelfPlacementPlanner.Plan(placementShelves, pendingPlacement)
                .Where(pair => pendingPlacement.ContainsKey(pair.Key)).SelectMany(pair => pair.Value).ToList();
            PlacementPreviewItems.ItemsSource = preview;
            ApplyPlacementButton.IsEnabled = pendingPlacement.Count > 0;
            CancelPlacementButton.IsEnabled = pendingPlacement.Count > 0;
            ItemPlacementStatusText.Text = $"Added {index} copies to preview across {pendingPlacement.Count} shelves. Drop more items, Apply to save, or cancel.";
        }
        catch (Exception exception)
        {
            pendingPlacement.Clear();
            foreach (var pair in previous)
            {
                pendingPlacement.Add(pair.Key, JsonSerializer.Deserialize<PlaceableItemCollection>(pair.Value)!);
            }
            ItemPlacementStatusText.Text = exception.Message;
        }
    }

    private void ApplyPlacement_Click(object sender, RoutedEventArgs e)
    {
        Dictionary<SceneGeometryViewModel, List<StoreContentPlacement>>? previewPlans = null;
        try
        {
            previewPlans = SceneShelfPlacementPlanner.Plan(placementShelves, pendingPlacement);
            foreach (var pair in pendingPlacement.ToList())
            {
                pair.Value.Items = pair.Value.Items.Select(item => MasterPlacementItemResolver.Resolve(item, store, true)).ToList();
                applyPlacement!(pair.Key, pair.Value);
                pendingPlacement.Remove(pair.Key);
            }
            CancelPreview();
            ItemPlacementStatusText.Text = "Placement saved. Select more items to add another batch.";
        }
        catch (Exception exception)
        {
            ApplyPlacementButton.IsEnabled = pendingPlacement.Count > 0;
            CancelPlacementButton.IsEnabled = pendingPlacement.Count > 0;
            // Keep only unapplied shelves visible and available to retry after a partial failure.
            if (previewPlans != null)
            {
                PlacementPreviewItems.ItemsSource = previewPlans.Where(pair => pendingPlacement.ContainsKey(pair.Key))
                    .SelectMany(pair => pair.Value).ToList();
            }
            ItemPlacementStatusText.Text = "Placement stopped; unapplied previews were kept: " + exception.Message;
        }
    }

    private void CancelPreview()
    {
        pendingPlacement.Clear();
        PlacementPreviewItems.ItemsSource = null;
        ApplyPlacementButton.IsEnabled = false;
        CancelPlacementButton.IsEnabled = false;
    }

    private void CancelPlacement_Click(object sender, RoutedEventArgs e)
    {
        CancelPreview();
        ItemPlacementStatusText.Text = "Preview cancelled.";
    }
}









