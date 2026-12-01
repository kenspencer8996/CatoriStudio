using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CatoriInterfaces.AvatarOutfits;
using CatoriUCLibrary.Objects.Outfits;
using CatoriUCLibrary.Views;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.Objects;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    internal const string PlacedGarmentDragFormat = "CatoriStudio.PlacedGarment";

    internal void MoveStoreGarment(long sceneId, Point position)
    {
        var placed = sceneGeometrys.Single(item => item.SceneGeometryId == sceneId);
        placed.X = Math.Max(0, position.X - placed.Width / 2);
        placed.Y = Math.Max(0, position.Y - placed.Height / 2);
        if (_renderedShapeVisuals.TryGetValue(sceneId, out var visuals))
        {
            foreach (var visual in visuals)
            {
                Canvas.SetLeft(visual, placed.X);
                Canvas.SetTop(visual, placed.Y);
            }
        }
        viewDesignerRepository.UpdateSceneGeometry(placed.ToEntity());
        _view.LayoutItemsComboBox.SelectedItem = placed;
        SetSceneGeometry(placed);
        MarkDirty();
    }

    internal void AddStoreGarment(AvatarOutfit outfit, Point position)
    {
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CatoriStudio", "StoreGarments");
        Directory.CreateDirectory(folder);
        string definition = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".json");
        AvatarOutfit snapshot = AvatarWardrobeStore.Snapshot(outfit);
        StoreGarmentThumbnail.Save(snapshot, Path.ChangeExtension(definition, ".png"));
        File.WriteAllText(definition, JsonSerializer.Serialize(snapshot, AvatarWardrobeStore.JsonOptions));
        AddLayoutComponent(new StudioViewComponentModel
        {
            Name = snapshot.Name,
            ComponentKind = "GarmentDisplayUC",
            DefinitionPath = definition,
            ImagePath = snapshot.ThumbnailImage,
            InitialWidth = 100,
            InitialHeight = 140,
        }, position);
    }
    private void PlayStoreGarment(ViewDesignerUserControls.ViewModels.SceneGeometryViewModel item, LayoutComponentMetadata metadata)
    {
        AvatarOutfit outfit = JsonSerializer.Deserialize<AvatarOutfit>(File.ReadAllText(metadata.DefinitionPath), AvatarWardrobeStore.JsonOptions)
            ?? throw new InvalidDataException("Store outfit definition is empty.");
        StoreGarmentThumbnail.Save(outfit, Path.ChangeExtension(metadata.DefinitionPath, ".png"));
        File.WriteAllText(metadata.DefinitionPath, JsonSerializer.Serialize(outfit, AvatarWardrobeStore.JsonOptions));
        var display = new GarmentDisplayUC
        {
            OutfitJson = File.ReadAllText(metadata.DefinitionPath),
            Width = item.Width,
            Height = item.Height,
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new System.Windows.Media.RotateTransform(item.RotationDegrees),
            Tag = item,
            Resources = (ResourceDictionary)_view.FindResource("StoreDisplayResources"),
        };
        Canvas.SetLeft(display, item.X);
        Canvas.SetTop(display, item.Y);
        Panel.SetZIndex(display, CanvasHelper.ToCanvasZ(item.ZIndex));
        Point? dragStart = null;
        display.PreviewMouseLeftButtonDown += (_, e) =>
        {
            dragStart = e.GetPosition(display);
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
            e.Handled = true;
        };
        display.PreviewMouseMove += (_, e) =>
        {
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                dragStart = null;
                return;
            }
            if (dragStart is not Point start)
            {
                return;
            }
            Point current = e.GetPosition(display);
            if (Math.Abs(current.X - start.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(current.Y - start.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }
            dragStart = null;
            e.Handled = true;
            DataObject data = display.CreateDragData();
            data.SetData(PlacedGarmentDragFormat, item.SceneGeometryId);
            DragDrop.DoDragDrop(display, data, DragDropEffects.Copy | DragDropEffects.Move);
        };
        display.ContextMenu = (ContextMenu)_view.FindResource("ComponentImageContextMenu");
        display.PreviewMouseRightButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
            display.ContextMenu.PlacementTarget = display;
            display.ContextMenu.IsOpen = true;
            e.Handled = true;
        };
        _view.DesignCanvas.Children.Add(display);
        TrackShapeVisual(item.SceneGeometryId, display);
    }
}


