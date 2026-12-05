using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;

public sealed class ActionZoneEditor : IDisposable
{
    public Views.ModelWorldSharpDXUC? World
    {
        get;
        private set;
    }
    private readonly Viewport3DX viewport;
    private readonly ActionZoneVisuals visuals;
    private readonly ActionZoneTracker tracker = new();
    private readonly ActionZoneAvatarSource avatars = new();
    private readonly HashSet<ActionZone> watched = new();
    private bool loading;
    private bool queued;
    private bool disposed;
    private Point3D? first;
    private ActionZone? draft;
    public ObservableCollection<ActionZone> Items { get; } = new();
    public ActionZone? Selected { get; private set; }
    public ActionZoneCameraController Camera { get; }
    public bool IsDrawing => draft is not null;
    public bool IsEditing
    {
        set => visuals.Visible = value;
    }
    public event Action? Changed;
    public event Action? DrawingStarted;
    public event Action<string>? StatusChanged;
    public event Action<ActionZone, Guid>? Triggered;

    public ActionZoneEditor(Viewport3DX viewport, GroupModel3D root)
    {
        this.viewport = viewport;
        visuals = new ActionZoneVisuals(root);
        Camera = new ActionZoneCameraController(viewport);
        Items.CollectionChanged += (_, _) => Rewire();
        avatars.Changed += QueueEvaluation;
        avatars.ResetRequested += () =>
        {
            ResetAvatars();
        };
        tracker.Entered += (zone, avatar) =>
        {
            if (zone.TargetView is not null)
            {
                Camera.Apply(zone.TargetView);
            }
            try
            {
                ExecuteAction(zone);
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
            {
                StatusChanged?.Invoke("ActionZone '" + zone.Name + "': " + exception.Message);
                return;
            }
            StatusChanged?.Invoke("ActionZone '" + zone.Name + "': " + (zone.HasAction ? "control action executed." : "camera changed."));
            Triggered?.Invoke(zone, avatar);
        };
    }
    public void SetLegacy(ModelScene models)
    {
        avatars.SetLegacy(models);
    }
    public void SetWorld(Views.ModelWorldSharpDXUC editor)
    {
        World = editor;
        avatars.SetWorld(editor);
    }
    public void ExecuteAction(ActionZone zone)
    {
        if (zone.HasAction)
        {
            (World ?? throw new InvalidOperationException("The ActionZone has no active 3D world."))
                .ExecuteKeyframeAction(zone.ActionTargetInstanceId, zone.ActionJson);
        }
    }
    public void Load(IEnumerable<ActionZone> zones)
    {
        var entries = zones.ToList();
        ActionZoneDocument.Validate(entries);
        loading = true;
        try
        {
            CancelDrawing();
            Items.Clear();
            foreach (var zone in entries)
            {
                Items.Add(zone);
            }
            Select(null);
            ResetAvatars();
            Camera.Reset();
        }
        finally
        {
            loading = false;
        }
    }
    public void Select(ActionZone? zone)
    {
        Selected = zone is not null && Items.Contains(zone) ? zone : null;
        visuals.Update(Items, Selected);
    }
    public void BeginDrawing(string name, double floor, double height)
    {
        if (string.IsNullOrWhiteSpace(name) || !double.IsFinite(floor) || !double.IsFinite(height) || height <= 0)
        {
            throw new ArgumentException("Enter a zone name, floor height and a positive trigger height.");
        }
        CancelDrawing();
        Evaluate();
        Camera.Remember();
        draft = new ActionZone { Name = name, FloorZ = floor, Height = height };
        DrawingStarted?.Invoke();
        StatusChanged?.Invoke("ActionZone: click two opposite floor corners. Escape cancels.");
    }
    public bool Click(Point pointer)
    {
        if (draft is null)
        {
            return false;
        }
        if (WorldPathDrawing.ProjectToHeight(viewport, pointer, draft.FloorZ) is not Point3D point)
        {
            StatusChanged?.Invoke("Tilt the camera so the floor is visible, then click the zone corner.");
            return true;
        }
        if (first is null)
        {
            first = point;
        }
        else if (Math.Abs(first.Value.X - point.X) >= .01 && Math.Abs(first.Value.Y - point.Y) >= .01)
        {
            draft.X1 = first.Value.X;
            draft.Y1 = first.Value.Y;
            draft.X2 = point.X;
            draft.Y2 = point.Y;
            var zone = draft;
            CancelDrawing();
            Items.Add(zone);
            Select(zone);
            StatusChanged?.Invoke("ActionZone drawn. Move the camera inside the room and Capture target view.");
        }
        return true;
    }
    public void Move(Point pointer)
    {
        if (draft is not null && first is Point3D start && WorldPathDrawing.ProjectToHeight(viewport, pointer, draft.FloorZ) is Point3D point)
        {
            visuals.Preview(new ActionZone { X1 = start.X, Y1 = start.Y, X2 = point.X, Y2 = point.Y, FloorZ = draft.FloorZ });
        }
    }
    public void CancelDrawing()
    {
        first = null;
        draft = null;
        visuals.Preview(null);
    }
    public void CaptureTarget()
    {
        var zone = Selected ?? throw new InvalidOperationException("Select an ActionZone first.");
        zone.TargetView = Camera.Capture();
        StatusChanged?.Invoke("Target view captured for '" + zone.Name + "'. Restore previous view to test avatar entry.");
    }
    public void PreviewTarget()
    {
        Camera.Apply(Selected?.TargetView ?? throw new InvalidOperationException("Capture a target camera view first."));
    }
    public void RemoveSelected()
    {
        if (Selected is not null)
        {
            Items.Remove(Selected);
            Select(null);
        }
    }
    public void ResetAvatars()
    {
        tracker.Reset();
        tracker.Update(Items, avatars.Read());
    }
    public void Evaluate()
    {
        if (!disposed && !loading)
        {
            tracker.Update(Items, avatars.Read());
        }
    }
    private void QueueEvaluation()
    {
        if (queued || disposed)
        {
            return;
        }
        queued = true;
        viewport.Dispatcher.BeginInvoke(() =>
        {
            queued = false;
            Evaluate();
        }, DispatcherPriority.DataBind);
    }
    private void Rewire()
    {
        foreach (var zone in watched)
        {
            zone.PropertyChanged -= ZoneChanged;
        }
        watched.Clear();
        foreach (var zone in Items)
        {
            watched.Add(zone);
            zone.PropertyChanged += ZoneChanged;
        }
        visuals.Update(Items, Selected);
        if (!loading)
        {
            Changed?.Invoke();
        }
    }
    private void ZoneChanged(object? sender, PropertyChangedEventArgs e)
    {
        visuals.Update(Items, Selected);
        if (!loading)
        {
            Changed?.Invoke();
        }
    }
    public void Dispose()
    {
        disposed = true;
        avatars.Dispose();
        foreach (var zone in watched)
        {
            zone.PropertyChanged -= ZoneChanged;
        }
    }
}
