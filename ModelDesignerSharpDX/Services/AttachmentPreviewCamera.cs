using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Services;

public static class AttachmentPreviewCamera
{
    public static void Fit(ModelDesignerSharpDXUC viewer, Rect3D bounds)
    {
        var viewport = viewer.Viewport;
        if (bounds.IsEmpty || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0)
        {
            return;
        }
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera)
        {
            viewer.FitBounds(bounds);
            return;
        }
        var forward = camera.LookDirection;
        var right = Vector3D.CrossProduct(forward, camera.UpDirection);
        if (forward.Length < 1e-9 || right.Length < 1e-9)
        {
            return;
        }
        forward.Normalize();
        right.Normalize();
        var up = Vector3D.CrossProduct(right, forward);
        up.Normalize();
        var projection = camera.GetProjectionMatrix3D(viewport.ActualWidth / viewport.ActualHeight);
        var center = new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z + bounds.SizeZ / 2);
        double distance = .01;
        // Fit the actual projected corners instead of a sphere, which leaves excess space in a wide editor.
        foreach (double x in new[] { bounds.X, bounds.X + bounds.SizeX })
        {
            foreach (double y in new[] { bounds.Y, bounds.Y + bounds.SizeY })
            {
                foreach (double z in new[] { bounds.Z, bounds.Z + bounds.SizeZ })
                {
                    var offset = new Point3D(x, y, z) - center;
                    double depth = Vector3D.DotProduct(offset, forward);
                    distance = Math.Max(distance, Math.Abs(Vector3D.DotProduct(offset, right) * projection.M11) * 1.15 - depth);
                    distance = Math.Max(distance, Math.Abs(Vector3D.DotProduct(offset, up) * projection.M22) * 1.15 - depth);
                }
            }
        }
        viewport.StopSpin();
        camera.Position = center - forward * distance;
        camera.LookDirection = forward * distance;
        double size = new Vector3D(bounds.SizeX, bounds.SizeY, bounds.SizeZ).Length;
        camera.NearPlaneDistance = Math.Min(.05, size / 100);
        camera.FarPlaneDistance = Math.Max(1000, distance + size * 2);
    }
}
