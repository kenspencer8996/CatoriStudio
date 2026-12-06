using System.Windows;
using System.Windows.Media.Media3D;
using CatoriUCLibrary.Views.Room3D;
using HelixToolkit.Wpf.SharpDX;

namespace RoomDesignerSharpDX.Services;

/// <summary>Moves an authored room line without changing its identity or assignments.</summary>
public sealed class SharpDXRoomPathDrag
{
    private readonly ModelDesignerSharpDX.Views.ModelDesignerSharpDXUC viewport;
    private readonly Room3DEditor editor;
    private RoomNamedLine? line;
    private Point3D origin;
    private Point3D start;
    private Point3D finish;
    private Vector3D delta;
    public bool IsDragging => line is not null;
    public event Action? Changed;

    public SharpDXRoomPathDrag(ModelDesignerSharpDX.Views.ModelDesignerSharpDXUC viewport, Room3DEditor editor)
    {
        this.viewport = viewport;
        this.editor = editor;
    }

    public bool Begin(Point pointer)
    {
        Cancel();
        double closest = 8;
        foreach (var candidate in editor.Lines)
        {
            Point a = viewport.Viewport.Project(new Point3D(candidate.StartX, candidate.StartY, .035));
            Point b = viewport.Viewport.Project(new Point3D(candidate.EndX, candidate.EndY, .035));
            Vector direction = b - a;
            if (direction.LengthSquared < .0001)
            {
                continue;
            }
            double fraction = Math.Clamp(Vector.Multiply(pointer - a, direction) / direction.LengthSquared, 0, 1);
            double distance = (pointer - (a + fraction * direction)).Length;
            if (distance < closest)
            {
                closest = distance;
                line = candidate;
            }
        }
        var floor = SharpDXRoomFloorProjection.FloorPoint(viewport.Viewport, pointer);
        if (line is null || floor is null)
        {
            Cancel();
            return false;
        }
        editor.Stop();
        origin = floor.Value;
        start = new Point3D(line.StartX, line.StartY, .035);
        finish = new Point3D(line.EndX, line.EndY, .035);
        return true;
    }

    public void Move(Point pointer)
    {
        if (line is null || SharpDXRoomFloorProjection.FloorPoint(viewport.Viewport, pointer) is not Point3D floor)
        {
            return;
        }
        delta = floor - origin;
        editor.Preview.Children.Clear();
        editor.Preview.Children.Add(Room3DGeometry.Line(start + delta, finish + delta, true));
    }

    public void End()
    {
        if (line is null)
        {
            return;
        }
        bool moved = delta.Length > .000001;
        if (moved)
        {
            line.StartX = start.X + delta.X;
            line.StartY = start.Y + delta.Y;
            line.EndX = finish.X + delta.X;
            line.EndY = finish.Y + delta.Y;
            editor.Load(editor.Save());
        }
        Cancel();
        if (moved)
        {
            Changed?.Invoke();
        }
    }

    public void Cancel()
    {
        line = null;
        delta = new Vector3D();
        editor.Preview.Children.Clear();
    }
}
