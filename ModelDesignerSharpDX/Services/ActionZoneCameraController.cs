using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ProjectionCamera = HelixToolkit.Wpf.SharpDX.ProjectionCamera;
namespace ModelDesignerSharpDX.Services;

public sealed class ActionZoneCameraController
{
    private readonly Viewport3DX viewport;
    private ActionZoneCamera? previous;
    public event Action? Changing;
    public event Action? Changed;

    public ActionZoneCameraController(Viewport3DX viewport)
    {
        this.viewport = viewport;
    }

    public ActionZoneCamera Capture()
    {
        var camera = viewport.Camera as ProjectionCamera ?? throw new InvalidOperationException("The scene needs a camera.");
        var result = new ActionZoneCamera
        {
            X = camera.Position.X, Y = camera.Position.Y, Z = camera.Position.Z,
            LookX = camera.LookDirection.X, LookY = camera.LookDirection.Y, LookZ = camera.LookDirection.Z,
            UpX = camera.UpDirection.X, UpY = camera.UpDirection.Y, UpZ = camera.UpDirection.Z,
            NearPlane = camera.NearPlaneDistance, FarPlane = camera.FarPlaneDistance,
            Orthographic = camera is HelixToolkit.Wpf.SharpDX.OrthographicCamera,
            Width = (camera as HelixToolkit.Wpf.SharpDX.OrthographicCamera)?.Width ?? 20,
            FieldOfView = (camera as HelixToolkit.Wpf.SharpDX.PerspectiveCamera)?.FieldOfView ?? 65
        };
        Validate(result);
        return result;
    }

    public void Remember()
    {
        previous ??= Capture();
    }

    public void Apply(ActionZoneCamera view)
    {
        Validate(view);
        Remember();
        Changing?.Invoke();
        ProjectionCamera camera = view.Orthographic
            ? new HelixToolkit.Wpf.SharpDX.OrthographicCamera { Width = view.Width }
            : new HelixToolkit.Wpf.SharpDX.PerspectiveCamera { FieldOfView = view.FieldOfView };
        camera.Position = new Point3D(view.X, view.Y, view.Z);
        camera.LookDirection = new Vector3D(view.LookX, view.LookY, view.LookZ);
        camera.UpDirection = new Vector3D(view.UpX, view.UpY, view.UpZ);
        camera.NearPlaneDistance = view.NearPlane;
        camera.FarPlaneDistance = view.FarPlane;
        viewport.Camera = camera;
        Changed?.Invoke();
    }

    public void Restore()
    {
        if (previous is null)
        {
            throw new InvalidOperationException("There is no previous camera view to restore.");
        }
        var view = previous;
        Apply(view);
        previous = null;
    }

    public void Reset()
    {
        previous = null;
    }

    public static void Validate(ActionZoneCamera view)
    {
        var values = new[] { view.X, view.Y, view.Z, view.LookX, view.LookY, view.LookZ, view.UpX, view.UpY, view.UpZ, view.Width, view.FieldOfView, view.NearPlane, view.FarPlane };
        var look = new Vector3D(view.LookX, view.LookY, view.LookZ);
        var up = new Vector3D(view.UpX, view.UpY, view.UpZ);
        if (values.Any(value => !double.IsFinite(value)) || look.Length < 1e-9 || up.Length < 1e-9
            || Vector3D.CrossProduct(look, up).Length < 1e-9 || view.Width <= 0 || view.FieldOfView <= 0 || view.FieldOfView >= 179
            || view.NearPlane <= 0 || view.FarPlane <= view.NearPlane)
        {
            throw new ArgumentException("The target camera view is invalid.");
        }
    }
}
