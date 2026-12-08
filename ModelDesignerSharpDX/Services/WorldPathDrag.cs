using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
/// <summary>Translates a complete authored path while preserving its shape and keyframes.</summary>
public sealed class WorldPathDrag
{
    private readonly Viewport3DX viewport;
    private WorldPathDefinition? path;
    private Point3D[] originals = Array.Empty<Point3D>();
    private Point screenStart;
    private Point3D? planeStart;
    private double height;
    private bool vertical;
    public bool IsDragging => path is not null;
    public WorldPathDrag(Viewport3DX viewport)
    {
        this.viewport = viewport;
    }
    public bool Begin(WorldPathDefinition selected, Point pointer, bool zAxis)
    {
        End();
        double closest = 9;
        for (int index = 1; index < selected.Points.Count; index++)
        {
            Point start = viewport.Project(selected.Points[index - 1].Position);
            Point finish = viewport.Project(selected.Points[index].Position);
            Vector direction = finish - start;
            if (direction.LengthSquared <= 0)
            {
                continue;
            }
            double fraction = Math.Clamp(Vector.Multiply(pointer - start, direction) / direction.LengthSquared, 0, 1);
            double distance = (pointer - (start + direction * fraction)).Length;
            if (distance < closest)
            {
                closest = distance;
                height = selected.Points[index - 1].Z + fraction * (selected.Points[index].Z - selected.Points[index - 1].Z);
                path = selected;
            }
        }
        if (path is null)
        {
            return false;
        }
        originals = path.Points.Select(point => point.Position).ToArray();
        screenStart = pointer;
        vertical = zAxis;
        planeStart = WorldPathDrawing.ProjectToHeight(viewport, pointer, height);
        if (!vertical && planeStart is null)
        {
            End();
            return false;
        }
        return true;
    }
    public void Move(Point pointer)
    {
        if (path is null || path.Points.Count != originals.Length)
        {
            End();
            return;
        }
        Vector3D delta;
        if (vertical)
        {
            var camera = viewport.Camera as HelixToolkit.Wpf.SharpDX.ProjectionCamera;
            double scale = camera is HelixToolkit.Wpf.SharpDX.OrthographicCamera ortho ? ortho.Width : camera?.LookDirection.Length ?? 100;
            delta = new Vector3D(0, 0, -(pointer.Y - screenStart.Y) * scale / Math.Max(100, viewport.ActualHeight));
        }
        else if (planeStart is Point3D start && WorldPathDrawing.ProjectToHeight(viewport, pointer, height) is Point3D current)
        {
            delta = current - start;
        }
        else
        {
            return;
        }
        for (int index = 0; index < originals.Length; index++)
        {
            var translated = originals[index] + delta;
            path.Points[index].X = translated.X;
            path.Points[index].Y = translated.Y;
            path.Points[index].Z = translated.Z;
        }
    }
    public void End()
    {
        path = null;
        originals = Array.Empty<Point3D>();
    }
}
