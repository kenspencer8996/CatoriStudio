using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ProjectionCamera = HelixToolkit.Wpf.SharpDX.ProjectionCamera;

namespace ModelDesignerSharpDX.Services;

public static class WorldPathDrawing
{
    public static Point3D? ProjectToHeight(Viewport3DX viewport, Point pointer, double height)
    {
        if (!double.IsFinite(height))
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }
        var point = ProjectToPlane(viewport, pointer, new Point3D(0, 0, height), new Vector3D(0, 0, 1));
        return point is Point3D result ? new Point3D(result.X, result.Y, height) : null;
    }

    /// <summary>Continue drawing on the ground from above, or in a vertical plane from the side.</summary>
    public static bool AddPointInView(WorldPathDefinition path, Viewport3DX viewport, Point pointer, double height)
    {
        if (!double.IsFinite(height))
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }
        if (viewport.Camera is not ProjectionCamera camera)
        {
            return false;
        }
        Point3D? point;
        if (WorldPathPointDrag.ResolveAxis("Auto", camera.LookDirection) != "XY")
        {
            var previous = path.Points.LastOrDefault();
            var focus = camera.Position + camera.LookDirection;
            var anchor = previous?.Position ?? new Point3D(focus.X, focus.Y, height);
            point = ProjectToPlane(viewport, pointer, anchor, new Vector3D(camera.LookDirection.X, camera.LookDirection.Y, 0));
        }
        else
        {
            point = ProjectToHeight(viewport, pointer, height);
        }
        return Append(path, point);
    }

    public static bool AddPoint(WorldPathDefinition path, Viewport3DX viewport, Point pointer, double height)
    {
        return Append(path, ProjectToHeight(viewport, pointer, height));
    }

    private static bool Append(WorldPathDefinition path, Point3D? point)
    {
        if (point is not Point3D position)
        {
            return false;
        }
        if (path.Points.LastOrDefault() is not { } previous || (previous.Position - position).Length > 0.000001)
        {
            path.Points.Add(new WorldPathPoint { X = position.X, Y = position.Y, Z = position.Z });
        }
        return true;
    }

    public static Point3D? ProjectToPlane(Viewport3DX viewport, Point pointer, Point3D anchor, Vector3D normal)
    {
        if (viewport.Camera is not ProjectionCamera camera || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0
            || !double.IsFinite(pointer.X) || !double.IsFinite(pointer.Y) || normal.Length < 1e-12)
        {
            return null;
        }
        var inverse = camera.GetViewProjectionMatrix3D(viewport.ActualWidth / viewport.ActualHeight) * viewport.GetViewportMatrix3D();
        if (!inverse.HasInverse)
        {
            return null;
        }
        inverse.Invert();
        var near = inverse.Transform(new Point3D(pointer.X, pointer.Y, 0));
        var middle = inverse.Transform(new Point3D(pointer.X, pointer.Y, .5));
        var direction = middle - near;
        if (!Finite(near) || !Finite(middle) || direction.Length < 1e-12)
        {
            return null;
        }
        direction.Normalize();
        normal.Normalize();
        double denominator = Vector3D.DotProduct(direction, normal);
        if (!double.IsFinite(denominator) || Math.Abs(denominator) < 1e-7)
        {
            return null;
        }
        double distance = Vector3D.DotProduct(anchor - near, normal) / denominator;
        if (!double.IsFinite(distance) || distance < 0)
        {
            return null;
        }
        var result = near + direction * distance;
        return Finite(result) ? result : null;
    }

    private static bool Finite(Point3D point)
    {
        return double.IsFinite(point.X) && double.IsFinite(point.Y) && double.IsFinite(point.Z);
    }
}
