using System.Numerics;
using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Services;

/// <summary>World-space measurement, selection dimensions and camera panning.</summary>
public sealed class SceneInspection
{
    private readonly Viewport3DX viewport;
    private readonly LineGeometryModel3D measurement;
    private readonly LineGeometryModel3D boundsVisual;
    private Point3D? first;
    private Point? panStart;
    private Point3D panPosition;
    private Vector3D panLook;
    public string DistanceText { get; private set; } = "Click start, then end on a surface (scene units).";
    public event Action? Changed;

    public SceneInspection(Viewport3DX viewport, LineGeometryModel3D measurement, LineGeometryModel3D boundsVisual)
    {
        this.viewport = viewport;
        this.measurement = measurement;
        this.boundsVisual = boundsVisual;
    }

    public void BeginMeasurement()
    {
        first = null;
        measurement.Geometry = null;
        DistanceText = "Click start, then end on a surface (scene units).";
        Changed?.Invoke();
    }

    public void Measure(Point pointer)
    {
        if (!double.IsFinite(pointer.X) || !double.IsFinite(pointer.Y))
        {
            DistanceText = "No surface at this point. Rotate the camera and try again.";
            Changed?.Invoke();
            return;
        }
        var hit = viewport.FindHits(pointer).OrderBy(hit => hit.Distance).FirstOrDefault();
        Point3D? point = hit is null
            ? viewport.UnProjectOnPlane(pointer, new Point3D(), new Vector3D(0, 0, 1))
            : new Point3D(hit.PointHit.X, hit.PointHit.Y, hit.PointHit.Z);
        if (point is null || !Finite(point.Value))
        {
            DistanceText = "No surface at this point. Rotate the camera and try again.";
        }
        else if (first is null)
        {
            first = point;
            measurement.Geometry = null;
            DistanceText = "Start selected. Click the end point.";
        }
        else
        {
            var line = new LineBuilder();
            line.AddLine(ToVector(first.Value), ToVector(point.Value));
            measurement.Geometry = line.ToLineGeometry3D();
            DistanceText = $"{(point.Value - first.Value).Length:0.######} scene units";
            first = null;
        }
        Changed?.Invoke();
    }

    public void ShowBounds(Rect3D bounds)
    {
        var lines = new LineBuilder();
        if (!bounds.IsEmpty)
        {
            for (int corner = 0; corner < 8; corner++)
            {
                var start = Corner(bounds, corner);
                for (int axis = 1; axis <= 4; axis *= 2)
                {
                    if ((corner & axis) == 0)
                    {
                        lines.AddLine(ToVector(start), ToVector(Corner(bounds, corner | axis)));
                    }
                }
            }
        }
        boundsVisual.Geometry = lines.ToLineGeometry3D();
    }

    private static Point3D Corner(Rect3D bounds, int index)
    {
        return new Point3D(bounds.X + ((index & 1) == 0 ? 0 : bounds.SizeX), bounds.Y + ((index & 2) == 0 ? 0 : bounds.SizeY), bounds.Z + ((index & 4) == 0 ? 0 : bounds.SizeZ));
    }

    private static bool Finite(Point3D point)
    {
        return double.IsFinite(point.X) && double.IsFinite(point.Y) && double.IsFinite(point.Z)
            && Math.Abs(point.X) <= float.MaxValue && Math.Abs(point.Y) <= float.MaxValue && Math.Abs(point.Z) <= float.MaxValue;
    }

    private static Vector3 ToVector(Point3D point)
    {
        return new Vector3((float)point.X, (float)point.Y, (float)point.Z);
    }

    public void BeginPan(Point pointer)
    {
        if (viewport.Camera is HelixToolkit.Wpf.SharpDX.ProjectionCamera camera)
        {
            panStart = pointer;
            panPosition = camera.Position;
            panLook = camera.LookDirection;
        }
    }

    public void Pan(Point pointer)
    {
        if (panStart is not Point start || viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera camera)
        {
            return;
        }
        var forward = panLook;
        if (forward.LengthSquared < 0.000001)
        {
            return;
        }
        forward.Normalize();
        var right = Vector3D.CrossProduct(forward, camera.UpDirection);
        if (right.LengthSquared < 0.000001)
        {
            return;
        }
        right.Normalize();
        var up = Vector3D.CrossProduct(right, forward);
        double width = camera is HelixToolkit.Wpf.SharpDX.OrthographicCamera ortho ? ortho.Width
            : 2 * panLook.Length * Math.Tan((camera as HelixToolkit.Wpf.SharpDX.PerspectiveCamera)?.FieldOfView * Math.PI / 360 ?? Math.PI / 8);
        double scale = width / Math.Max(1, viewport.ActualWidth);
        camera.Position = panPosition + (right * (start.X - pointer.X) + up * (pointer.Y - start.Y)) * scale;
        camera.LookDirection = panLook;
    }

    public void EndPan()
    {
        panStart = null;
    }
}
