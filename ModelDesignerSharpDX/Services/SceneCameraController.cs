using System.Windows.Media.Media3D;
using System.Windows;
using System.Windows.Input;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Services;

public sealed class SceneCameraController
{
    private readonly Viewport3DX viewport;
    private bool updatingClipping;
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

    public bool HandleKey(Key key, ModifierKeys modifiers)
    {
        if ((modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) != 0)
        {
            return false;
        }
        if (key == Key.Home)
        {
            viewport.StopSpin();
            Fit();
            return true;
        }
        if (key is Key.Add or Key.OemPlus)
        {
            return ZoomBy(.8);
        }
        if (key is Key.Subtract or Key.OemMinus)
        {
            return ZoomBy(1.25);
        }
        var pointer = key switch
        {
            Key.Left => new Point(40, 0),
            Key.Right => new Point(-40, 0),
            Key.Up => new Point(0, 40),
            Key.Down => new Point(0, -40),
            _ => (Point?)null
        };
        if (pointer is not Point destination)
        {
            return false;
        }
        var pan = new ScreenSpacePan();
        if (!pan.Begin(viewport, new Point()))
        {
            return false;
        }
        viewport.StopSpin();
        pan.Move(viewport, destination);
        pan.End();
        return true;
    }

    private bool ZoomBy(double factor)
    {
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera active)
        {
            return false;
        }
        viewport.StopSpin();
        if (active is HelixToolkit.Wpf.SharpDX.OrthographicCamera orthographic)
        {
            orthographic.Width = Math.Clamp(orthographic.Width * factor, .001, 1e12);
            return true;
        }
        double distance = active.LookDirection.Length;
        if (distance < .000001)
        {
            return false;
        }
        var target = active.Position + active.LookDirection;
        var look = active.LookDirection * (Math.Clamp(distance * factor, Math.Max(.001, active.NearPlaneDistance * 2), 1e12) / distance);
        active.Position = target - look;
        active.LookDirection = look;
        active.FarPlaneDistance = Math.Max(active.FarPlaneDistance, look.Length * 2);
        return true;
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
    // Mouse zoom, the view cube and restored camera poses must retain the visible scene depth range.
    public void UpdateClipping()
    {
        if (updatingClipping)
        {
            return;
        }
        updatingClipping = true;
        try
        {
            UpdateClipRange();
        }
        finally
        {
            updatingClipping = false;
        }
    }

    private void UpdateClipRange()
    {
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera active)
        {
            return;
        }
        var forward = active.LookDirection;
        if (forward.Length < 1e-9)
        {
            return;
        }
        forward.Normalize();
        var bounds = viewport.FindBounds3D();
        if (bounds.IsEmpty)
        {
            return;
        }
        double nearest = double.PositiveInfinity;
        double farthest = double.NegativeInfinity;
        foreach (double x in new[] { bounds.X, bounds.X + bounds.SizeX })
        {
            foreach (double y in new[] { bounds.Y, bounds.Y + bounds.SizeY })
            {
                foreach (double z in new[] { bounds.Z, bounds.Z + bounds.SizeZ })
                {
                    double depth = Vector3D.DotProduct(new Point3D(x, y, z) - active.Position, forward);
                    nearest = Math.Min(nearest, depth);
                    farthest = Math.Max(farthest, depth);
                }
            }
        }
        if (!double.IsFinite(farthest) || farthest <= 0)
        {
            return;
        }
        double requiredFar = farthest * 1.05 + .01;
        if (double.IsFinite(requiredFar) && active.FarPlaneDistance < requiredFar)
        {
            active.FarPlaneDistance = requiredFar;
        }
        if (active.NearPlaneDistance >= farthest)
        {
            active.NearPlaneDistance = nearest > 0 ? nearest * .5 : Math.Min(.001, farthest * .01);
        }
    }
    
}
