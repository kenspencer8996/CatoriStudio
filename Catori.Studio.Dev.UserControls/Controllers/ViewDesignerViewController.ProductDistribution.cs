using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.ViewModels;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private void ApplyAndDistributeStoreProducts(SceneGeometryViewModel destination, PlaceableItemCollection collection)
    {
        var otherShelves = sceneGeometrys.Where(item => item.SceneId == destination.SceneId
            && item.MajorItemType == "Shelf" && item.SceneGeometryId != destination.SceneGeometryId).ToList();
        // Validate unrelated shelf layouts before replacing any stock on the destination.
        _ = SceneShelfProductLayout.Plan(otherShelves, sceneGeometrys);
        ApplyStoreContents(destination, collection);
        DistributeAppliedSceneProducts(destination);
    }

    private void DistributeAppliedSceneProducts(SceneGeometryViewModel destination)
    {
        var shelves = sceneGeometrys.Where(item => item.SceneId == destination.SceneId && item.MajorItemType == "Shelf").ToList();
        var updates = SceneShelfProductLayout.Plan(shelves, sceneGeometrys);
        foreach (var update in updates)
        {
            var product = update.Product;
            product.X = update.Bounds.X;
            product.Y = update.Bounds.Y;
            product.Width = update.Bounds.Width;
            product.Height = update.Bounds.Height;
            product.RotationDegrees = update.Rotation;
            viewDesignerRepository.UpdateSceneGeometry(product.ToEntity());
            if (_renderedShapeVisuals.TryGetValue(product.SceneGeometryId, out var visuals))
            {
                foreach (var visual in visuals.OfType<FrameworkElement>())
                {
                    Canvas.SetLeft(visual, product.X);
                    Canvas.SetTop(visual, product.Y);
                    visual.Width = product.Width;
                    visual.Height = product.Height;
                    visual.RenderTransformOrigin = new Point(.5, .5);
                    visual.RenderTransform = new System.Windows.Media.RotateTransform(product.RotationDegrees);
                }
            }
        }
        _view.DesignCanvas.UpdateLayout();
        MarkDirty();
    }
}


