using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class AttachmentPointPreviewController : IDisposable
{
    private readonly AttachmentPointEditorWindow view;
    private readonly AttachmentPointCollection points;
    private readonly ContextMenu menu;
    private Point rightStart;
    private Point3D? pickedPosition;
    public AttachmentPointPreviewScene Scene { get; }

    public AttachmentPointPreviewController(AttachmentPointEditorWindow view, WorldModelInstance model, Matrix3D? worldTransform, AttachmentPointCollection points)
    {
        this.view = view;
        this.points = points;
        menu = (ContextMenu)view.FindResource("AttachmentSurfaceContextMenu");
        var markers = (GroupModel3D)view.FindResource("AttachmentPreviewMarkers");
        Scene = new AttachmentPointPreviewScene(view.AttachmentPreviewViewer, model, worldTransform, points, markers,
            (PointGeometryModel3D)view.FindResource("AttachmentPreviewDots"),
            (PointGeometryModel3D)view.FindResource("AttachmentPreviewSelectedDot"),
            (LineGeometryModel3D)view.FindResource("AttachmentPreviewDirections"));
    }

    public void RightDown(MouseButtonEventArgs e)
    {
        rightStart = e.GetPosition(view.AttachmentPreviewViewer.Viewport);
        pickedPosition = null;
        menu.IsOpen = false;
    }

    public void RightUp(MouseButtonEventArgs e)
    {
        var pointer = e.GetPosition(view.AttachmentPreviewViewer.Viewport);
        if ((pointer - rightStart).Length <= 4)
        {
            view.Dispatcher.BeginInvoke(() => OpenAt(pointer), System.Windows.Threading.DispatcherPriority.Input);
        }
    }

    public bool OpenAt(Point pointer)
    {
        pickedPosition = null;
        menu.IsOpen = false;
        if (Scene.IsDisposed || !Scene.TryPick(pointer, out var local))
        {
            return false;
        }
        pickedPosition = local;
        menu.PlacementTarget = view.AttachmentPreviewViewer.Viewport;
        menu.Placement = PlacementMode.RelativePoint;
        menu.HorizontalOffset = pointer.X;
        menu.VerticalOffset = pointer.Y;
        menu.IsOpen = true;
        return true;
    }

    public void NamePickedPoint()
    {
        menu.IsOpen = false;
        if (pickedPosition is not Point3D local || !view.Controller.CommitDraft())
        {
            return;
        }
        var prompt = new AttachmentPointNameWindow(local) { Owner = view };
        if (prompt.ShowDialog() == true && prompt.Controller.CreatedPoint is { } point)
        {
            points.Add(point);
            view.AttachmentPointsGrid.SelectedItem = point;
            view.AttachmentPointsGrid.ScrollIntoView(point);
            view.AttachmentEditorStatus.Text = "Added " + point.Name + " at " + prompt.Controller.PositionText + ". Apply, then save the Studio view.";
        }
        pickedPosition = null;
    }

    public void Select(AttachmentPointDefinition? point)
    {
        Scene.Select(point);
    }

    public void Fit()
    {
        Scene.Fit();
    }

    public void ShowMarkers(bool visible)
    {
        Scene.ShowMarkers(visible);
    }

    public void Dispose()
    {
        menu.IsOpen = false;
        pickedPosition = null;
        Scene.Dispose();
    }
}
