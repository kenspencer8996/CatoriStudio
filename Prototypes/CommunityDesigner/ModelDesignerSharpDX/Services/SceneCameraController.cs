using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Services;

public sealed class SceneCameraController
{
    private readonly Viewport3DX viewport;
    private readonly HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera;

    public SceneCameraController(Viewport3DX viewport, HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera)
    {
        this.viewport = viewport;
        this.camera = camera;
    }

    public void Reset()
    {
        viewport.Camera = camera;
        viewport.ModelUpDirection = new Vector3D(0, 0, 1);
        viewport.ChangeDirection(new Vector3D(-9, 12, -6.5), new Vector3D(0, 0, 1), 0);
        camera.Position = new Point3D(9, -12, 8);
        camera.LookDirection = new Vector3D(-9, 12, -6.5);
        camera.UpDirection = new Vector3D(0, 0, 1);
        camera.FieldOfView = 45;
        camera.NearPlaneDistance = 0.05;
        camera.FarPlaneDistance = 1000;
    }

    public void ResetForGlbAnimation()
    {
        viewport.Camera = camera;
        viewport.ModelUpDirection = new Vector3D(0, 1, 0);
        viewport.ChangeDirection(new Vector3D(-9, -6.5, -12), new Vector3D(0, 1, 0), 0);
        camera.Position = new Point3D(9, 8, 12);
        camera.LookDirection = new Vector3D(-9, -6.5, -12);
        camera.UpDirection = new Vector3D(0, 1, 0);
        camera.FieldOfView = 45;
    }

    public void Fit()
    {
        Fit(viewport.FindBounds3D());
    }

    public void Fit(Rect3D bounds)
    {
        // Fit a sphere enclosing the world bounds using the toolkit camera API.
        if (bounds.IsEmpty || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0)
        {
            return;
        }
        var center = new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z + bounds.SizeZ / 2);
        double radius = new Vector3D(bounds.SizeX, bounds.SizeY, bounds.SizeZ).Length / 2;
        if (!double.IsFinite(radius) || radius <= 0)
        {
            return;
        }
        var activeCamera = viewport.Camera as HelixToolkit.Wpf.SharpDX.ProjectionCamera ?? camera;
        // Put the near plane inside the bounds radius, even for very small authored assets.
        activeCamera.NearPlaneDistance = Math.Min(0.05, radius / 100);
        viewport.ZoomExtents(center, radius, 0);
        activeCamera.FarPlaneDistance = Math.Max(1000, activeCamera.LookDirection.Length + radius * 2);
    }
}
