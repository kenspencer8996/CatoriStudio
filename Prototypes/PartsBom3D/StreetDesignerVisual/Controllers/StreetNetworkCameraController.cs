using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Controllers;
public sealed class StreetNetworkCameraController
{
    private readonly StreetNetworkWindow view;
    public StreetNetworkCameraController(StreetNetworkWindow view)
    {
        this.view = view;
    }
    public void Reset()
    {
        var viewport = view.NetworkSurface.Designer.Viewport;
        viewport.ModelUpDirection = new Vector3D(0, 0, 1);
        if (viewport.Camera is HelixToolkit.Wpf.SharpDX.ProjectionCamera camera)
        {
            camera.Position = new Point3D(0, 0, 1400);
            camera.LookDirection = new Vector3D(0, 0, -1400);
            camera.UpDirection = new Vector3D(0, 1, 0);
            camera.NearPlaneDistance = .05;
            camera.FarPlaneDistance = 10000;
        }
    }
    public void FrameAll()
    {
        var bounds = Rect3D.Empty;
        foreach (var model in view.NetworkSurface.Models.Items.Where(m => m.IsVisible))
        {
            bounds.Union(view.NetworkSurface.Models.GetControl(model.InstanceId).WorldBounds);
        }
        Reset();
        if (!bounds.IsEmpty)
        {
            view.NetworkSurface.Designer.FitBounds(bounds);
        }
    }
    public bool HasVisibleComponent()
    {
        var viewport = view.NetworkSurface.Designer.Viewport;
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera camera || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0)
        {
            return false;
        }
        var matrix = camera.GetViewProjectionMatrix3D(viewport.ActualWidth / viewport.ActualHeight);
        foreach (var model in view.NetworkSurface.Models.Items.Where(m => m.IsVisible))
        {
            var b = view.NetworkSurface.Models.GetControl(model.InstanceId).WorldBounds;
            var center = new Point3D(b.X + b.SizeX / 2, b.Y + b.SizeY / 2, b.Z + b.SizeZ / 2);
            var forward = camera.LookDirection;
            forward.Normalize();
            double distance = Vector3D.DotProduct(center - camera.Position, forward);
            var projected = matrix.Transform(center);
            if (distance >= camera.NearPlaneDistance && distance <= camera.FarPlaneDistance && Math.Abs(projected.X) <= 1 && Math.Abs(projected.Y) <= 1)
            {
                return true;
            }
        }
        return false;
    }
    public void EnsureVisible()
    {
        var viewport = view.NetworkSurface.Designer.Viewport;
        if (viewport.ActualWidth > 0 && viewport.ActualHeight > 0 && view.NetworkSurface.Models.Items.Count > 0 && !HasVisibleComponent())
        {
            FrameAll();
        }
    }
}
