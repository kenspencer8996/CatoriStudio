using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
/// <summary>Marker picking and perspective-correct movement along an authored XYZ path.</summary>
public sealed class WorldKeyframeMarkerEditing
{
    private readonly Viewport3DX viewport;
    private WorldPathDefinition? path;
    public WorldPathKeyframe? DraggedFrame { get; private set; }
    public WorldKeyframeMarkerEditing(Viewport3DX viewport)
    {
        this.viewport = viewport;
    }
    private Matrix3D Projection => (viewport.Camera ?? throw new InvalidOperationException("The world camera is not available.")).GetViewProjectionMatrix3D(Math.Max(1, viewport.ActualWidth) / Math.Max(1, viewport.ActualHeight));
    private Point Project(Point3D point, Matrix3D projection)
    {
        var normalized = projection.Transform(point);
        return new Point((normalized.X + 1) * viewport.ActualWidth / 2, (1 - normalized.Y) * viewport.ActualHeight / 2);
    }
    private static double Depth(Point3D point, Matrix3D projection)
    {
        return point.X * projection.M14 + point.Y * projection.M24 + point.Z * projection.M34 + projection.M44;
    }
    public IReadOnlyList<WorldPathKeyframe> HitTest(WorldPathDefinition selected, Point pointer)
    {
        if (selected.Points.Count == 0)
        {
            return Array.Empty<WorldPathKeyframe>();
        }
        var projection = Projection;
        return selected.Keyframes.Select(frame =>
        {
            var point = WorldPathMetrics.PositionAtPercent(selected, frame.PositionPercent);
            double distance = Depth(point, projection) > 0 ? (Project(point, projection) - pointer).Length : double.PositiveInfinity;
            return (Frame: frame, Distance: distance);
        }).Where(hit => hit.Distance <= 12).OrderBy(hit => hit.Distance).Select(hit => hit.Frame).ToArray();
    }
    public WorldPathKeyframe? Begin(WorldPathDefinition selected, Point pointer, WorldPathKeyframe? preferred)
    {
        End();
        var frames = HitTest(selected, pointer);
        if (frames.Count == 0)
        {
            return null;
        }
        path = selected;
        DraggedFrame = preferred is not null && frames.Contains(preferred) ? preferred : frames[0];
        return DraggedFrame;
    }
    public bool Move(Point pointer)
    {
        if (path is null || DraggedFrame is null)
        {
            return false;
        }
        if (!path.Keyframes.Contains(DraggedFrame))
        {
            End();
            return false;
        }
        double total = WorldPathMetrics.Length(path);
        if (total <= 0)
        {
            return true;
        }
        var projection = Projection;
        double distanceBefore = 0;
        double closest = double.PositiveInfinity;
        double candidate = DraggedFrame.PositionPercent;
        for (int index = 1; index < path.Points.Count; index++)
        {
            var start = path.Points[index - 1].Position;
            var finish = path.Points[index].Position;
            double length = (finish - start).Length;
            double startDepth = Depth(start, projection);
            double finishDepth = Depth(finish, projection);
            if (length > 0 && startDepth > 0 && finishDepth > 0)
            {
                Point first = Project(start, projection);
                Vector direction = Project(finish, projection) - first;
                if (direction.LengthSquared > 0)
                {
                    double screenFraction = Math.Clamp(Vector.Multiply(pointer - first, direction) / direction.LengthSquared, 0, 1);
                    double distance = (pointer - (first + direction * screenFraction)).Length;
                    double fraction = screenFraction * startDepth / ((1 - screenFraction) * finishDepth + screenFraction * startDepth);
                    double percent = Math.Clamp((distanceBefore + length * fraction) / total * 100, 0, 100);
                    if (distance < closest - 0.000001 || Math.Abs(distance - closest) <= 0.000001 && Math.Abs(percent - DraggedFrame.PositionPercent) < Math.Abs(candidate - DraggedFrame.PositionPercent))
                    {
                        closest = distance;
                        candidate = percent;
                    }
                }
            }
            distanceBefore += length;
        }
        if (double.IsFinite(closest))
        {
            DraggedFrame.PositionPercent = candidate;
        }
        return true;
    }
    public void End()
    {
        path = null;
        DraggedFrame = null;
    }
}
