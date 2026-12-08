using GeometryModel3D = System.Windows.Media.Media3D.GeometryModel3D;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using CatoriUCLibrary.Views.Room3D;
using ModelDesignerSharpDX.Views;

namespace RoomDesignerSharpDX.Services;

public sealed class SharpDXRoomInteraction
{
    private readonly ModelDesignerSharpDXUC viewport;
    private readonly Room3DEditor editor;
    private readonly Func<object?, GeometryModel3D?> resolveHit;
    private readonly SharpDXRoomPathDrag pathDrag;
    public event Action? Changed;
    private string? drawingName;
    private Point3D? first;
    private bool hotspot;
    private double duration;
    private long target;
    private Vector3D? dragOffset;
    private Point? resizeStart;
    private double resizeScale;
    private Point? rotationStart;
    private double rotationDegrees;
    public Func<Model3D, bool>? IsMoveHandle { get; set; }
    public Func<Model3D, bool>? IsRotationHandle { get; set; }
    public Func<Model3D, bool>? IsResizeHandle { get; set; }
    public bool IsDrawing => drawingName is not null;
    public event Action<string>? Status;

    public SharpDXRoomInteraction(ModelDesignerSharpDXUC viewport, Room3DEditor editor, Func<object?, GeometryModel3D?> resolveHit)
    {
        this.viewport = viewport;
        this.editor = editor;
        this.resolveHit = resolveHit;
        pathDrag = new SharpDXRoomPathDrag(viewport, editor);
        pathDrag.Changed += () => Changed?.Invoke();
    }

    public void Begin(string name, bool isHotspot, double seconds, long targetSceneId)
    {
        Cancel();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Enter a name before drawing.");
        }
        if (editor.Lines.Any(line => line.Name == name) || editor.Hotspots.Any(region => region.Name == name))
        {
            throw new ArgumentException("Enter a unique, nonempty name for the line or hotspot.");
        }
        drawingName = name;
        hotspot = isHotspot;
        duration = seconds;
        target = targetSceneId;
        viewport.Focus();
        viewport.Cursor = Cursors.Cross;
        Status?.Invoke("Click the floor for the first point, then the second point. Escape cancels.");
    }

    public void Cancel()
    {
        pathDrag.Cancel();
        drawingName = null;
        first = null;
        dragOffset = null;
        resizeStart = null;
        rotationStart = null;
        editor.Preview.Children.Clear();
        viewport.Cursor = null;
    }

    public void ClickFloor(Point3D point)
    {
        if (drawingName is null)
        {
            return;
        }
        if (first is null)
        {
            first = point;
            return;
        }
        if (hotspot)
        {
            editor.AddHotspot(drawingName, first.Value, point, target);
        }
        else
        {
            editor.AddLine(drawingName, first.Value, point, duration);
        }
        string name = drawingName;
        Cancel();
        Status?.Invoke("Created " + name + ".");
    }

    public bool MouseDown(Point point, bool editing, int clickCount)
    {
        var floor = SharpDXRoomFloorProjection.FloorPoint(viewport.Viewport, point);
        if (drawingName is not null)
        {
            if (floor.HasValue)
            {
                ClickFloor(floor.Value);
            }
            return true;
        }
        if (editing && pathDrag.Begin(point))
        {
            return true;
        }
        foreach (var hit in Hits(point))
        {
            if (editing && editor.SelectedModel is not null && IsMoveHandle?.Invoke(hit) == true)
            {
                EndDrag();
                editor.Stop();
                if (floor.HasValue)
                {
                    dragOffset = editor.SelectedPosition - floor.Value;
                    viewport.Cursor = Cursors.SizeAll;
                    Status?.Invoke("Drag the green grip to move the room on the floor. Drag the orange arc to rotate.");
                }
                return true;
            }
            if (editing && editor.SelectedModel is not null && IsRotationHandle?.Invoke(hit) == true)
            {
                EndDrag();
                editor.Stop();
                rotationStart = point;
                rotationDegrees = editor.SelectedModel.Rotation;
                viewport.Cursor = Cursors.ScrollWE;
                Status?.Invoke("Drag left or right to rotate the object. Release to finish.");
                return true;
            }
            if (editing && editor.SelectedModel is not null && IsResizeHandle?.Invoke(hit) == true)
            {
                resizeStart = point;
                resizeScale = editor.SelectedModel.Scale;
                viewport.Cursor = Cursors.SizeNWSE;
                return true;
            }
            var model = editor.FindModel(hit);
            if (model is not null && editing)
            {
                editor.Select(model);
                editor.Stop();
                if (floor.HasValue)
                {
                    dragOffset = editor.SelectedPosition - floor.Value;
                }
                return true;
            }
            var region = editor.FindHotspot(hit);
            if (region is not null)
            {
                Status?.Invoke(region.Name + " â†’ scene " + region.TargetSceneId + ". Double-click to test navigation.");
                if (!editing || clickCount == 2)
                {
                    editor.ActivateHotspot(region);
                }
                return true;
            }
        }
        return false;
    }

    public void MouseMove(Point point, bool pressed)
    {
        if (pressed && pathDrag.IsDragging)
        {
            pathDrag.Move(point);
            return;
        }
        if (pressed && rotationStart.HasValue)
        {
            editor.RotateSelected(rotationDegrees + point.X - rotationStart.Value.X);
            Status?.Invoke("Rotation: " + editor.SelectedModel?.Rotation.ToString("0") + "°. Release to finish.");
            return;
        }
        if (pressed && resizeStart.HasValue)
        {
            editor.ResizeSelected(resizeScale * Math.Exp((point.X - resizeStart.Value.X - point.Y + resizeStart.Value.Y) / 180));
            return;
        }
        var floor = SharpDXRoomFloorProjection.FloorPoint(viewport.Viewport, point);
        if (!floor.HasValue)
        {
            return;
        }
        if (drawingName is not null && first.HasValue)
        {
            editor.Preview.Children.Clear();
            editor.Preview.Children.Add(hotspot ? Room3DGeometry.Hotspot(first.Value, floor.Value, true) : Room3DGeometry.Line(first.Value, floor.Value, true));
        }
        else if (pressed && dragOffset.HasValue)
        {
            editor.MoveSelected(floor.Value + dragOffset.Value);
        }
    }

    public void EndDrag()
    {
        pathDrag.End();
        viewport.Cursor = null;
        dragOffset = null;
        resizeStart = null;
        rotationStart = null;
    }

    private IEnumerable<GeometryModel3D> Hits(Point point)
    {
        return viewport.Viewport.FindHits(point)
            .OrderBy(hit => hit.Distance)
            .Select(hit => resolveHit(hit.ModelHit))
            .OfType<GeometryModel3D>();
    }
}


