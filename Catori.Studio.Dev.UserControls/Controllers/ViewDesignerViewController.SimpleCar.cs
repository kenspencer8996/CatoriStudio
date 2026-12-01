using Catori.Studio.Dev.UserControls.Objects;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ViewDesignerUserControls.Views;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private void PlaySimpleCar(SceneGeometryViewModel item, string imagePath)
    {
        var metadata = LayoutComponentsMetadataHelper.GetLayoutComponentMetadata(item);
        Enum.TryParse<CatoriUCLibrary.Views.CarHeading>(metadata?.Heading, out var heading);
        var car = new SimpleCar
        {
            Heading = heading,
            FollowPathDirection = metadata?.FollowPathDirection ?? true,
            ImageSource = new BitmapImage(new Uri(imagePath, UriKind.Absolute)),
            Width = item.Width > 0 ? item.Width : 240,
            Height = item.Height > 0 ? item.Height : 120,
            Tag = item,
            ToolTip = GetComponentMovementDescription(item),
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new RotateTransform(item.RotationDegrees),
            ContextMenu = (ContextMenu)_view.FindResource("ComponentImageContextMenu")
        };
        Point? dragStart = null;
        Point originalPosition = default;
        car.PreviewMouseLeftButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
            if (!item.IsLocked && ReferenceEquals(car.Parent, _view.DesignCanvas))
            {
                dragStart = e.GetPosition(_view.DesignCanvas);
                originalPosition = new Point(item.X, item.Y);
                car.CaptureMouse();
            }
            e.Handled = true;
        };
        car.PreviewMouseMove += (_, e) =>
        {
            if (dragStart is not Point start || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }
            Vector delta = e.GetPosition(_view.DesignCanvas) - start;
            Canvas.SetLeft(car, Math.Max(0, originalPosition.X + delta.X));
            Canvas.SetTop(car, Math.Max(0, originalPosition.Y + delta.Y));
            e.Handled = true;
        };
        car.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (dragStart == null)
            {
                return;
            }
            dragStart = null;
            item.X = Canvas.GetLeft(car);
            item.Y = Canvas.GetTop(car);
            car.ReleaseMouseCapture();
            if (item.X != originalPosition.X || item.Y != originalPosition.Y)
            {
                MarkDirty();
            }
            e.Handled = true;
        };
        car.LostMouseCapture += (_, _) =>
        {
            if (dragStart != null)
            {
                dragStart = null;
                item.X = Canvas.GetLeft(car);
                item.Y = Canvas.GetTop(car);
                if (item.X != originalPosition.X || item.Y != originalPosition.Y)
                {
                    MarkDirty();
                }
            }
        };
        car.PreviewMouseRightButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            car.ContextMenu.PlacementTarget = car;
            car.ContextMenu.IsOpen = true;
            e.Handled = true;
        };
        Canvas.SetLeft(car, item.X);
        Canvas.SetTop(car, item.Y);
        Panel.SetZIndex(car, CanvasHelper.ToCanvasZ(item.ZIndex));
        _view.DesignCanvas.Children.Add(car);
        TrackShapeVisual(item.SceneGeometryId, car);
    }
}
