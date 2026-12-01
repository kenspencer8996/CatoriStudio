using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.UserControls.Objects;
using CatoriUCLibrary.Objects.PersonItems;
using CatoriUCLibrary.Views;
using ViewDesignerUserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    internal void AddStorePersonItem(PersonItem template, Point position)
    {
        ItemUC? existing = _view.DesignCanvas.Children.OfType<ItemUC>()
            .FirstOrDefault(control => ReferenceEquals(control.Item, template));
        if (existing?.Tag is SceneGeometryViewModel placed)
        {
            bool onShelf = sceneGeometrys.Where(shelf => shelf.MajorItemType is "Shelf" or "Table" or "Rack")
                .Any(shelf => ShelfPlacementGeometry.Region(shelf).Contains(ShelfPlacementGeometry.Rotation(shelf).Inverse.Transform(position)));
            Size size = ItemDisplaySizing.Resolve(template, new Size(placed.Width, placed.Height), onShelf);
            placed.Width = size.Width;
            placed.Height = size.Height;
            existing.Width = size.Width;
            existing.Height = size.Height;
            placed.X = Math.Max(0, position.X - placed.Width / 2);
            placed.Y = Math.Max(0, position.Y - placed.Height / 2);
            Canvas.SetLeft(existing, placed.X);
            Canvas.SetTop(existing, placed.Y);
            viewDesignerRepository.UpdateSceneGeometry(placed.ToEntity());
            _view.LayoutItemsComboBox.SelectedItem = placed;
            SetSceneGeometry(placed);
            MarkDirty();
            return;
        }
        PersonItem item = JsonSerializer.Deserialize<PersonItem>(JsonSerializer.Serialize(template))!;
        item.Id = Guid.NewGuid().ToString("N");
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CatoriStudio", "PersonItems");
        Directory.CreateDirectory(folder);
        string definition = Path.Combine(folder, item.Id + ".json");
        File.WriteAllText(definition, JsonSerializer.Serialize(item));
        AddLayoutComponent(new StudioViewComponentModel
        {
            Name = item.ItemName,
            ComponentKind = "ItemUC",
            DefinitionPath = definition,
            ImagePath = item.ImagePath,
            InitialWidth = 90,
            InitialHeight = 100,
        }, position);
    }
    private void PlayStorePersonItem(SceneGeometryViewModel item, LayoutComponentMetadata metadata)
    {
        PlayStoreItem(item, JsonSerializer.Deserialize<PersonItem>(File.ReadAllText(metadata.DefinitionPath))!);
    }

    private void PlayStorePlacementImage(SceneGeometryViewModel item, LayoutComponentMetadata metadata)
    {
        PlayStoreItem(item, new PersonItem { ItemName = item.ItemName, ImagePath = metadata.ImagePath });
    }

    private void PlayStoreItem(SceneGeometryViewModel item, PersonItem definition)
    {
        var control = new ItemUC
        {
            Item = definition,
            Width = item.Width,
            Height = item.Height,
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new System.Windows.Media.RotateTransform(item.RotationDegrees),
            Tag = item,
            
        };
        Canvas.SetLeft(control, item.X);
        Canvas.SetTop(control, item.Y);
        Panel.SetZIndex(control, CanvasHelper.ToCanvasZ(item.ZIndex));
        control.PreviewMouseLeftButtonDown += (_, _) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
        };
        _view.DesignCanvas.Children.Add(control);
        TrackShapeVisual(item.SceneGeometryId, control);
    }
}



