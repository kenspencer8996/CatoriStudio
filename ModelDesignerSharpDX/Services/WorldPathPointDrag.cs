using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ProjectionCamera = HelixToolkit.Wpf.SharpDX.ProjectionCamera;

namespace ModelDesignerSharpDX.Services;

/// <summary>Locks a point's editing plane and camera projection for one drag.</summary>
public sealed class WorldPathPointDrag
{
    private readonly Viewport3DX viewport;
    private WorldPathPoint? point;
    private Point mouseStart;
    private Point3D pointStart;
    private Point3D intersectionStart;
    private Vector3D planeNormal;
    private Matrix3D inverseProjection;
    private double viewportWidth;
    private double viewportHeight;
    private bool screenDistance;
    private double altitudeSign;
    public bool IsDragging => point is not null;
    public string EffectiveAxis { get; private set; } = "XY";

    public WorldPathPointDrag(Viewport3DX viewport)
    {
        this.viewport = viewport;
    }

    public static string ResolveAxis(string selectedAxis, Vector3D lookDirection)
    {
        if (selectedAxis is "XY" or "XZ" or "YZ" or "Z")
        {
            return selectedAxis;
        }
        if (!Finite(lookDirection) || lookDirection.Length < 1e-12)
        {
            return "Z";
        }
        lookDirection.Normalize();
        return Math.Abs(lookDirection.Z) >= Math.Max(Math.Abs(lookDirection.X), Math.Abs(lookDirection.Y)) ? "XY" : Math.Abs(lookDirection.X) >= Math.Abs(lookDirection.Y) ? "YZ" : "XZ";
    }

    public double HitDistance(Point3D position, Point pointer)
    {
        if (viewport.Camera is not ProjectionCamera camera || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0
            || !Finite(position) || !Finite(pointer))
        {
            return double.PositiveInfinity;
        }
        var projection = camera.GetViewProjectionMatrix3D(viewport.ActualWidth / viewport.ActualHeight);
        double depth = position.X * projection.M14 + position.Y * projection.M24 + position.Z * projection.M34 + projection.M44;
        if (!double.IsFinite(depth) || depth <= 0)
        {
            return double.PositiveInfinity;
        }
        var projected = projection.Transform(position);
        var screen = new Point((projected.X + 1) * viewport.ActualWidth / 2, (1 - projected.Y) * viewport.ActualHeight / 2);
        return Finite(screen) ? (screen - pointer).Length : double.PositiveInfinity;
    }

    public WorldPathPoint? HitTest(WorldPathDefinition path, Point pointer, WorldPathPoint? preferred)
    {
        WorldPathPoint? closest = null;
        double distance = 12;
        foreach (var candidate in path.Points)
        {
            double candidateDistance = HitDistance(candidate.Position, pointer);
            if (candidateDistance <= 12 && (closest is null || candidateDistance < distance - 0.5
                || Math.Abs(candidateDistance - distance) <= 0.5 && ReferenceEquals(candidate, preferred)))
            {
                closest = candidate;
                distance = candidateDistance;
            }
        }
        return closest;
    }

    public bool Begin(WorldPathPoint selected, Point pointer, string selectedAxis)
    {
        End();
        if (viewport.Camera is not ProjectionCamera camera || !Finite(camera.LookDirection)
            || camera.LookDirection.Length < 1e-12 || !Finite(pointer) || !Finite(selected.Position))
        {
            return false;
        }
        viewportWidth = viewport.ActualWidth;
        viewportHeight = viewport.ActualHeight;
        if (!double.IsFinite(viewportWidth) || !double.IsFinite(viewportHeight) || viewportWidth <= 0 || viewportHeight <= 0)
        {
            return false;
        }
        // Read the current camera, not the renderer's previous-frame matrices.
        inverseProjection = camera.GetViewProjectionMatrix3D(viewportWidth / viewportHeight);
        if (!inverseProjection.HasInverse)
        {
            return false;
        }
        inverseProjection.Invert();
        EffectiveAxis = ResolveAxis(selectedAxis, camera.LookDirection);
        pointStart = selected.Position;
        mouseStart = pointer;
        screenDistance = false;
        altitudeSign = 1;
        planeNormal = EffectiveAxis switch
        {
            "XY" => new Vector3D(0, 0, 1),
            "XZ" => new Vector3D(0, 1, 0),
            "YZ" => new Vector3D(1, 0, 0),
            _ => new Vector3D(camera.LookDirection.X, camera.LookDirection.Y, 0)
        };
        // Manual Z also works directly overhead, where a vertical plane is edge-on.
        if (planeNormal.Length < 1e-8)
        {
            planeNormal = camera.LookDirection;
            screenDistance = true;
        }
        planeNormal.Normalize();
        if (Intersect(pointer) is not Point3D initial)
        {
            return false;
        }
        intersectionStart = initial;
        if (EffectiveAxis == "Z" && !screenDistance)
        {
            if (Intersect(new Point(pointer.X, pointer.Y - 1)) is not Point3D above
                || Math.Abs(above.Z - initial.Z) < 1e-12)
            {
                return false;
            }
            altitudeSign = above.Z >= initial.Z ? 1 : -1;
        }
        point = selected;
        return true;
    }

    public bool Move(Point pointer)
    {
        if (point is null || !Finite(pointer))
        {
            return false;
        }
        // Keep the initial screen X so horizontal movement cannot affect altitude.
        var constrained = EffectiveAxis == "Z" ? new Point(mouseStart.X, pointer.Y) : pointer;
        if (Intersect(constrained) is not Point3D current)
        {
            return false;
        }
        var delta = current - intersectionStart;
        var position = EffectiveAxis switch
        {
            "XY" => new Point3D(pointStart.X + delta.X, pointStart.Y + delta.Y, pointStart.Z),
            "XZ" => new Point3D(pointStart.X + delta.X, pointStart.Y, pointStart.Z + delta.Z),
            "YZ" => new Point3D(pointStart.X, pointStart.Y + delta.Y, pointStart.Z + delta.Z),
            _ => new Point3D(pointStart.X, pointStart.Y, pointStart.Z + (screenDistance ? Math.Sign(mouseStart.Y - pointer.Y) * delta.Length : delta.Z * altitudeSign))
        };
        if (!Finite(position))
        {
            return false;
        }
        if (EffectiveAxis == "Z")
        {
            point.Z = position.Z;
        }
        else
        {
            point.X = position.X;
            point.Y = position.Y;
            point.Z = position.Z;
        }
        return true;
    }

    public void End()
    {
        point = null;
    }

    private Point3D? Intersect(Point pointer)
    {
        double x = 2 * pointer.X / viewportWidth - 1;
        double y = 1 - 2 * pointer.Y / viewportHeight;
        var near = inverseProjection.Transform(new Point3D(x, y, 0));
        var middle = inverseProjection.Transform(new Point3D(x, y, 0.5));
        var direction = middle - near;
        if (!Finite(near) || !Finite(direction) || direction.Length < 1e-12)
        {
            return null;
        }
        direction.Normalize();
        double denominator = Vector3D.DotProduct(direction, planeNormal);
        if (Math.Abs(denominator) < 1e-7)
        {
            return null;
        }
        double distance = Vector3D.DotProduct(pointStart - near, planeNormal) / denominator;
        if (!double.IsFinite(distance) || distance < 0)
        {
            return null;
        }
        var result = near + direction * distance;
        return Finite(result) ? result : null;
    }

    private static bool Finite(Point point)
    {
        return double.IsFinite(point.X) && double.IsFinite(point.Y);
    }

    private static bool Finite(Point3D point)
    {
        return double.IsFinite(point.X) && double.IsFinite(point.Y) && double.IsFinite(point.Z);
    }

    private static bool Finite(Vector3D vector)
    {
        return double.IsFinite(vector.X) && double.IsFinite(vector.Y) && double.IsFinite(vector.Z);
    }
}

