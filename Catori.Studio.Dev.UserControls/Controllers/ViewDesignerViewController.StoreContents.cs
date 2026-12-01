using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Views;
using CatoriInterfaces.AvatarOutfits;
using CatoriUCLibrary.Objects.Outfits;
using CatoriUCLibrary.Objects.PersonItems;
using ViewDesignerUserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private void CompleteStoreDestinationRectangle()
    {
        if (_isDrawingEnabled && _selectedGeometry?.MajorItemType is "Shelf" or "Table" or "Rack"
            && string.Equals(_selectedGeometry.ItemType, "Rectangle", StringComparison.OrdinalIgnoreCase)
            && _rectangleHelper._currentRectangle is { Width: > 0, Height: > 0 })
        {
            StopDrawing();
        }
    }

    private bool TryOpenStoreDestinationDrawingMenu(MouseButtonEventArgs e)
    {
        if (_view.LayoutItemsComboBox.SelectedItem is not SceneGeometryViewModel destination
            || destination.MajorItemType is not ("Shelf" or "Table" or "Rack")
            || !string.Equals(destination.ItemType, "Rectangle", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        if (!ReferenceEquals(_selectedGeometry, destination))
        {
            SetSceneGeometry(destination);
        }
        ContextMenu? menu = _view.DesignCanvas.ContextMenu;
        if (menu == null)
        {
            return false;
        }
        _view.StartDrawingMenuItem.IsEnabled = true;
        menu.PlacementTarget = _view.DesignCanvas;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
        e.Handled = true;
        return true;
    }

    private bool SelectStoreDestinationAt(Point point)
    {
        var destination = StoreDestinationBounds.FindAt(sceneGeometrys, point);
        if (destination == null)
        {
            return false;
        }
        _view.LayoutItemsComboBox.SelectedItem = destination;
        SetSceneGeometry(destination);
        return true;
    }

    internal void OpenStoreContents()
    {
        CompleteStoreDestinationRectangle();
        SceneGeometryViewModel? destination = _view.LayoutItemsComboBox.SelectedItem as SceneGeometryViewModel ?? _selectedGeometry;
        if (destination == null)
        {
            MessageBox.Show(Window.GetWindow(_view), "Select the shelf, table or rack geometry first.", "Destination contents");
            return;
        }
        if (!string.Equals(destination.ItemType, "Rectangle", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(Window.GetWindow(_view), $"{destination.ItemName} has item type '{destination.ItemType}'. Set its item type to Rectangle.", "Destination contents");
            return;
        }
        if (StoreDestinationBounds.Get(destination).IsEmpty)
        {
            MessageBox.Show(Window.GetWindow(_view), $"{destination.ItemName} is a Rectangle, but has no placement area yet. Select it, then draw its rectangle over the usable shelf, table or rack area.", "Destination contents");
            return;
        }
        try
        {
            PlaceableItemCollection collection = string.IsNullOrWhiteSpace(destination.ItemDataJson)
                ? new PlaceableItemCollection() : JsonSerializer.Deserialize<PlaceableItemCollection>(destination.ItemDataJson)!;
            collection.DestinationId = destination.SceneGeometryId;
            collection.SceneId = checked((int)(destination.SceneId ?? 0));
            if (new[] { "Shelf", "Table", "Rack" }.Contains(destination.MajorItemType))
            {
                collection.DestinationType = destination.MajorItemType!;
            }
            var sources = new List<PlaceableItemEntity>();
            foreach (SceneGeometryViewModel item in sceneGeometrys)
            {
                LayoutComponentMetadata? metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item);
                if (metadata?.ComponentKind is not ("PersonItemUC" or "ItemUC" or "GarmentDisplayUC"))
                {
                    continue;
                }
                sources.Add(new PlaceableItemEntity
                {
                    ItemName = item.ItemName,
                    ImagePath = metadata.ImagePath,
                    ItemDefinitionId = checked((int)item.SceneGeometryId),
                });
            }
            var window = new StoreContentsWindow(destination.ItemName, collection, sources,
                settings => ApplyStoreContents(destination, settings))
            {
                Owner = Window.GetWindow(_view),
            };
            window.Show();
        }
        catch (Exception exception)
        {
            MessageBox.Show(Window.GetWindow(_view), exception.Message, "Destination contents");
        }
    }

    private void ApplyStoreContents(SceneGeometryViewModel destination, PlaceableItemCollection collection)
    {
        if (!sceneGeometrys.Contains(destination) || destination.SceneId != _activeScene?.LayoutSceneId)
        {
            throw new InvalidOperationException("Return to the destination's scene before applying its contents.");
        }
        List<StoreContentPlacement> plan = ShelfPlacementGeometry.Plan(collection, destination);
        foreach (PlaceableItemEntity item in collection.Items)
        {
            item.DestinationId = checked((int)destination.SceneGeometryId);
            item.DestinationType = collection.DestinationType;
        }
        foreach (var placement in plan)
        {
            if (!File.Exists(placement.Item.ImagePath))
            {
                throw new FileNotFoundException("The source item image is missing.", placement.Item.ImagePath);
            }
        }
        var before = sceneGeometrys.Select(item => item.SceneGeometryId).ToHashSet();
        var created = new List<long>();
        try
        {
            foreach (var placement in plan)
            {
                Point center = new(placement.Bounds.X + placement.Bounds.Width / 2, placement.Bounds.Y + placement.Bounds.Height / 2);
                AddStorePersonItem(new PersonItem
                {
                    ItemName = placement.Item.ItemName,
                    Price = placement.Item.Price,
                    ShelfWidth = placement.Bounds.Width,
                    ShelfHeight = placement.Bounds.Height,
                    PlacedWidth = placement.Item.PlacedWidth,
                    PlacedHeight = placement.Item.PlacedHeight,
                    IsForSale = true,
                    IsContainer = PlacementItemContainerPolicy.IsContainer(placement.Item.ItemType, placement.Item.ItemName),
                    ImagePath = placement.Item.ImagePath
                }, center);
                SceneGeometryViewModel placed = sceneGeometrys.Last();
                placed.SceneContainerId = destination.SceneContainerId;
                placed.X = placement.Bounds.X;
                placed.Y = placement.Bounds.Y;
                placed.Width = placement.Bounds.Width;
                placed.Height = placement.Bounds.Height;
                placed.RotationDegrees = placement.RotationDegrees;
                viewDesignerRepository.UpdateSceneGeometry(placed.ToEntity());
                if (_renderedShapeVisuals.TryGetValue(placed.SceneGeometryId, out var visuals))
                {
                    foreach (FrameworkElement visual in visuals.OfType<FrameworkElement>())
                    {
                        Canvas.SetLeft(visual, placed.X);
                        Canvas.SetTop(visual, placed.Y);
                        visual.Width = placed.Width;
                        visual.Height = placed.Height;
                        visual.RenderTransformOrigin = new Point(.5, .5);
                        visual.RenderTransform = new System.Windows.Media.RotateTransform(placed.RotationDegrees);
                    }
                }
                created.Add(placed.SceneGeometryId);
            }
        }
        catch
        {
            foreach (var item in sceneGeometrys.Where(item => !before.Contains(item.SceneGeometryId)).ToList())
            {
                RemoveGeneratedStock(item);
            }
            throw;
        }
        foreach (var item in sceneGeometrys.Where(item => collection.GeneratedSceneItemIds.Contains(item.SceneGeometryId)).ToList())
        {
            RemoveGeneratedStock(item);
        }
        collection.GeneratedSceneItemIds = created;
        destination.MajorItemType = collection.DestinationType;
        destination.ItemDataJson = JsonSerializer.Serialize(collection);
        viewDesignerRepository.UpdateSceneGeometry(destination.ToEntity());
        _view.LayoutItemsComboBox.SelectedItem = destination;
        SetSceneGeometry(destination);
        _view.TotalLayoutItemsLabel.Content = sceneGeometrys.Count;
        MarkDirty();
    }

    private void RemoveGeneratedStock(SceneGeometryViewModel item)
    {
        if (!viewDesignerRepository.DeleteSceneGeometry(item.SceneGeometryId))
        {
            throw new InvalidOperationException("Could not replace the destination's previous stock.");
        }
        RemoveRenderedItem(item.SceneGeometryId);
        sceneGeometrys.Remove(item);
    }
}





