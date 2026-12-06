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
    private void PlayPilotAirplane(SceneGeometryViewModel item)
    {
        
        
        var airplane = new CatoriUCLibrary.Views.PilotAirplaneUC
        {
            Width = item.Width > 0 ? item.Width : 300,
            Height = item.Height > 0 ? item.Height : 180,
            Tag = item,
            ToolTip = "Drop an avatar here to fly from the cockpit",
            RenderTransformOrigin = new Point(.5, .5),
            RenderTransform = new RotateTransform(item.RotationDegrees),
            ContextMenu = (ContextMenu)_view.FindResource("ComponentImageContextMenu")
        };
        Point? dragStart = null;
        Point originalPosition = default;
        airplane.PreviewMouseLeftButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            SetSceneGeometry(item);
            if (!item.IsLocked && ReferenceEquals(airplane.Parent, _view.DesignCanvas))
            {
                dragStart = e.GetPosition(_view.DesignCanvas);
                originalPosition = new Point(item.X, item.Y);
                airplane.CaptureMouse();
            }
            e.Handled = true;
        };
        airplane.PreviewMouseMove += (_, e) =>
        {
            if (dragStart is not Point start || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }
            Vector delta = e.GetPosition(_view.DesignCanvas) - start;
            Canvas.SetLeft(airplane, Math.Max(0, originalPosition.X + delta.X));
            Canvas.SetTop(airplane, Math.Max(0, originalPosition.Y + delta.Y));
            e.Handled = true;
        };
        airplane.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if (dragStart == null)
            {
                return;
            }
            dragStart = null;
            item.X = Canvas.GetLeft(airplane);
            item.Y = Canvas.GetTop(airplane);
            airplane.ReleaseMouseCapture();
            if (item.X != originalPosition.X || item.Y != originalPosition.Y)
            {
                MarkDirty();
            }
            e.Handled = true;
        };
        airplane.LostMouseCapture += (_, _) =>
        {
            if (dragStart != null)
            {
                dragStart = null;
                item.X = Canvas.GetLeft(airplane);
                item.Y = Canvas.GetTop(airplane);
                if (item.X != originalPosition.X || item.Y != originalPosition.Y)
                {
                    MarkDirty();
                }
            }
        };
        airplane.PreviewMouseRightButtonDown += (_, e) =>
        {
            _view.LayoutItemsComboBox.SelectedItem = item;
            airplane.ContextMenu.PlacementTarget = airplane;
            airplane.ContextMenu.IsOpen = true;
            e.Handled = true;
        };
        Canvas.SetLeft(airplane, item.X);
        Canvas.SetTop(airplane, item.Y);
        Panel.SetZIndex(airplane, CanvasHelper.ToCanvasZ(item.ZIndex));
        _view.DesignCanvas.Children.Add(airplane);
        TrackShapeVisual(item.SceneGeometryId, airplane);
        _dragManager.RegisterDropTarget(airplane);
    }
}
