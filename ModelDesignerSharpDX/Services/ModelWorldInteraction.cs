using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public sealed class ModelWorldInteraction
{

    private readonly Viewport3DX viewport;
    private readonly ModelWorld world;
    private Point start;
    private Point3D? floorStart;
    private double x;
    private double y;
    private double z;
    private double rotation;
    private double scale;
    private double scaleX;
    private double scaleY;
    private double scaleZ;
    private double extent;
    private readonly WorldScaleDrag scaleDrag = new();
    private string mode = "Move";
    private string axis = "Z";
    public GroupModel3D? Handles
    {
        get;
        set;
    }
    public bool HasMoved { get; private set; }
    public string Mode => mode;
    public string Axis => axis;
    public bool IsDragging { get; private set; }
    public ModelWorldInteraction(Viewport3DX viewport, ModelWorld world)
    {
        this.viewport = viewport;
        this.world = world;
    }
    public bool Begin(Point pointer, string selectedMode, string selectedAxis)
    {
        End();
        
        if (BeginHandle(pointer, selectedAxis))
        {
            return true;
        }
        var hits = viewport.FindHits(pointer).OrderBy(hit => hit.Distance).ToArray();
        var first = hits.FirstOrDefault();
        if (first?.ModelHit is Element3D element && element.Name.StartsWith("WorldHandle"))
        {
            selectedMode = element.Name[11..];
        }
        else
        {
            world.Select(world.FindHit(first?.ModelHit));
        }
        var data = world.Selected;
        if (data is null || !data.IsVisible)
        {
            return false;
        }
        mode = selectedMode;
        axis = selectedAxis;
        CaptureStart(pointer, data);
        HasMoved = false;
        IsDragging = true;
        return true;
    }
    public bool BeginHandle(Point pointer, string selectedAxis)
    {
        string? handleMode = WorldTransformHandlePicking.HitTest(viewport, Handles, pointer);
        if (handleMode is null || world.Selected is not { IsVisible: true } selected)
        {
            return false;
        }
        End();
        mode = handleMode;
        axis = selectedAxis;
        CaptureStart(pointer, selected);
        HasMoved = false;
        IsDragging = true;
        return true;
    }
    public void Rebase(Point pointer)
    {
        if (IsDragging && world.Selected is WorldModelInstance data)
        {
            CaptureStart(pointer, data);
        }
    }
    private void CaptureStart(Point pointer, WorldModelInstance data)
    {
        start = pointer;
        x = data.X;
        y = data.Y;
        z = data.Z;
        rotation = axis == "X" ? data.RotationX : axis == "Y" ? data.RotationY : data.RotationZ;
        scaleX = data.ScaleX;
        scaleY = data.ScaleY;
        scaleZ = data.ScaleZ;
        scale = axis == "X" ? data.ScaleX : axis == "Y" ? data.ScaleY : data.ScaleZ;
        var bounds = world.GetControl(data.InstanceId).WorldBounds;
        extent = Math.Max(0.01, new Vector3D(bounds.SizeX, bounds.SizeY, bounds.SizeZ).Length);
        floorStart = WorldPathDrawing.ProjectToHeight(viewport, pointer, bounds.Z);
        if (mode == "Scale")
        {
            var center = WorldTransformHandlePicking.Project(viewport, world.GetControl(data.InstanceId).Transform.Transform(world.GetControl(data.InstanceId).Pivot));
            var handle = Handles is { Children.Count: > 2 }
                ? WorldTransformHandlePicking.Project(viewport, Handles.Children[2].Transform.Transform(new Point3D())) : null;
            scaleDrag.Begin(pointer, center ?? pointer, handle ?? pointer);
        }
    }
    public static double MeasureDistance(
    Point3D point1,
    Point3D point2)
    {
        return (point2 - point1).Length;
    }
    public void Move(Point pointer)
    {
        if (!IsDragging || world.Selected is not WorldModelInstance data)
        {
            return;
        }
        if (mode == "Move" && axis != "Z" && floorStart is null)
        {
            CaptureStart(pointer, data);
            return;
        }
        HasMoved |= (pointer - start).Length > 3;
        double dx = pointer.X - start.X;
        double dy = pointer.Y - start.Y;
        if (mode == "Rotate")
        {
            if (axis == "X")
            {
                data.RotationX = rotation + dx;
            }
            else if (axis == "Y")
            {
                data.RotationY = rotation + dx;
            }
            else
            {
                data.RotationZ = rotation + dx;
            }
        }
        else if (mode == "Scale")
        {
            double value = Math.Clamp(scale * scaleDrag.Factor(pointer), 0.000001, 1000000);
            if (axis is "XY" or "Uniform")
            {
                double factor = value / scale;
                data.ScaleX = scaleX * factor;
                data.ScaleY = scaleY * factor;
                data.ScaleZ = scaleZ * factor;
            }
            else if (axis == "X")
            {
                data.ScaleX = value;
            }
            else if (axis == "Y")
            {
                data.ScaleY = value;
            }
            else
            {
                data.ScaleZ = value;
            }
        }
        else if (axis == "Z")
        {
            var inverse = world.GetControl(data.InstanceId).AttachmentFrame;
            inverse.Invert();
            var delta = inverse.Transform(new Vector3D(0, 0, -dy * extent / Math.Max(100, viewport.ActualHeight)));
            data.X = x + delta.X;
            data.Y = y + delta.Y;
            data.Z = z + delta.Z;
        }
        else if (floorStart is Point3D origin)
        {
            var point = WorldPathDrawing.ProjectToHeight(viewport, pointer, world.GetControl(data.InstanceId).WorldBounds.Z);
            if (point is Point3D floor)
            {
                var inverse = world.GetControl(data.InstanceId).AttachmentFrame;
                inverse.Invert();
                var delta = inverse.Transform(floor - origin);
                if (axis is "X" or "XY")
                {
                    data.X = x + delta.X;
                }
                if (axis is "Y" or "XY")
                {
                    data.Y = y + delta.Y;
                }
            }
        }
    }
    public void End()
    {
        IsDragging = false;
    }
}
