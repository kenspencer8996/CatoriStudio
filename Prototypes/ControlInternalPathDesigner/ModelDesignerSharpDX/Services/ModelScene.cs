using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HelixToolkit.SharpDX.Model.Scene;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Services;

public sealed class ModelScene : IDisposable
{
    private readonly ModelDesignerSharpDXUC viewer;
    private readonly ObservableCollection<ModelPlacement> items = new();
    private readonly Dictionary<Guid, ModelControl> controls = new();
    private readonly HashSet<Guid> failedPreparation = new();
    private volatile bool needsPreparation;
    private int preparationQueued;
    private bool loading;
    private bool disposed;
    public ReadOnlyObservableCollection<ModelPlacement> Items { get; }
    public ModelPlacement? Selected { get; private set; }
    public string Status { get; private set; } = "";
    public event Action? Changed;
    public event Action? SelectionChanged;
    public event Action? StatusChanged;

    public ModelScene(ModelDesignerSharpDXUC viewer)
    {
        this.viewer = viewer;
        Items = new ReadOnlyObservableCollection<ModelPlacement>(items);
        viewer.Loaded += ViewerReady;
        viewer.Unloaded += ViewerUnloaded;
        viewer.IsVisibleChanged += ViewerVisibilityChanged;
        viewer.Viewport.OnRendered += ViewerRendered;
    }

    public ModelPlacement Add(ModelPlacement data)
    {
        Verify();
        if (data.Id == Guid.Empty || items.Any(item => item.Id == data.Id))
        {
            throw new ArgumentException("Model IDs must be nonempty and unique.");
        }
        var control = new ModelControl(data);
        controls.Add(data.Id, control);
        viewer.AddObject(control);
        data.PropertyChanged += PlacementChanged;
        items.Add(data);
        Select(data);
        needsPreparation = true;
        QueuePreparation();
        if (!loading)
        {
            Changed?.Invoke();
        }
        Report(control.ActionMap.Mappings.Count == 0 ? "Model added. Save its .actions.json in the mapper, then reload actions." : "Animated model added.");
        return data;
    }

    public void Load(IEnumerable<ModelPlacement> entries)
    {
        Verify();
        var data = entries.ToList();
        if (data.Any(item => item.Id == Guid.Empty) || data.Select(item => item.Id).Distinct().Count() != data.Count)
        {
            throw new InvalidDataException("Model IDs must be nonempty and unique.");
        }
        loading = true;
        try
        {
            Clear();
            var warnings = new List<string>();
            foreach (var item in data)
            {
                try
                {
                    Add(item);
                }
                catch (Exception exception)
                {
                    // Retain unavailable assets in saved data so saving cannot silently delete them.
                    item.PropertyChanged += PlacementChanged;
                    items.Add(item);
                    warnings.Add(item.Name + ": " + exception.Message);
                }
            }
            Select(items.FirstOrDefault());
            Report(string.Join(Environment.NewLine, warnings));
        }
        finally
        {
            loading = false;
        }
    }

    public void Select(ModelPlacement? data)
    {
        Verify();
        if (data is not null && !items.Contains(data))
        {
            throw new ArgumentException("The model is not in this scene.");
        }
        if (!ReferenceEquals(data, Selected))
        {
            Selected = data;
            SelectionChanged?.Invoke();
        }
    }

    public ModelControl GetControl(Guid id)
    {
        Verify();
        return controls.GetValueOrDefault(id) ?? throw new InvalidOperationException("The model could not be loaded. Check its asset paths.");
    }

    public void PlayAction(Guid id, string action)
    {
        Verify();
        var control = GetControl(id);
        CatoriInterfaces.KeyframeCommands.Validate(control, CatoriInterfaces.KeyframeCommands.Read(action));
        if (control.IsPrepared && Ready())
        {
            ((CatoriInterfaces.IKeyframeAnimatable)control).ExecuteKeyframe(action);
        }
        else
        {
            control.PendingAction = action;
            failedPreparation.Remove(id);
            needsPreparation = true;
            QueuePreparation();
        }
        Report("Playing " + control.Placement.Name + ": " + action);
    }

    public void ReloadActions(Guid id, string? path = null)
    {
        var control = GetControl(id);
        string map = path ?? (string.IsNullOrWhiteSpace(control.Placement.ActionsPath) ? ModelActionMap.SidecarPath(control.Placement.ModelPath) : control.Placement.ActionsPath);
        control.ReloadActions(map);
        control.Placement.ActionsPath = map;
        Changed?.Invoke();
        SelectionChanged?.Invoke();
        Report("Actions reloaded from " + Path.GetFileName(map));
    }

    public void Pause(Guid id)
    {
        var control = GetControl(id);
        control.PendingAction = null;
        control.PauseAnimation();
        Report("Model animation paused.");
    }

    public void Stop(Guid id)
    {
        GetControl(id).StopAnimation();
        Report("Model animation stopped.");
    }

    public void Fit(Guid id)
    {
        var bounds = GetControl(id).MotionBounds;
        if (bounds.IsEmpty)
        {
            throw new InvalidOperationException("The model is still preparing. Try Fit Model after preparation completes.");
        }
        viewer.FitBounds(bounds);
    }

    public void Remove(Guid id)
    {
        Verify();
        var data = items.Single(item => item.Id == id);
        data.PropertyChanged -= PlacementChanged;
        if (controls.Remove(id, out var control))
        {
            viewer.RemoveObject(control);
            control.Dispose();
        }
        failedPreparation.Remove(id);
        items.Remove(data);
        if (ReferenceEquals(Selected, data))
        {
            Select(items.FirstOrDefault());
        }
        if (!loading)
        {
            Changed?.Invoke();
        }
    }

    public void Clear()
    {
        foreach (var data in items.ToArray())
        {
            Remove(data.Id);
        }
    }

    public void PauseAll()
    {
        foreach (var control in controls.Values)
        {
            control.PendingAction = null;
            control.PauseAnimation();
        }
    }

    public bool SelectHit(object? hit)
    {
        var node = hit is Element3D element ? element.SceneNode : hit as SceneNode;
        while (node is not null)
        {
            var model = controls.Values.FirstOrDefault(control => ReferenceEquals(control.SceneNode, node));
            if (model is not null)
            {
                Select(model.Placement);
                return true;
            }
            node = node.Parent;
        }
        return false;
    }

    private void PlacementChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ModelPlacement data && controls.TryGetValue(data.Id, out var control))
        {
            if (e.PropertyName is nameof(ModelPlacement.X) or nameof(ModelPlacement.Y) or nameof(ModelPlacement.Z) or nameof(ModelPlacement.Rotation) or nameof(ModelPlacement.Scale))
            {
                control.ApplyPlacement();
            }
        }
        if (!loading)
        {
            Changed?.Invoke();
        }
    }

    private bool Ready()
    {
        return viewer.IsLoaded && viewer.IsVisible && viewer.Viewport.EffectsManager is not null && viewer.Viewport.RenderHost?.IsRendering == true;
    }

    private void QueuePreparation()
    {
        if (Interlocked.Exchange(ref preparationQueued, 1) != 0)
        {
            return;
        }
        viewer.Dispatcher.BeginInvoke(() =>
        {
            Interlocked.Exchange(ref preparationQueued, 0);
            if (disposed || !Ready())
            {
                return;
            }
            needsPreparation = false;
            foreach (var control in controls.Values.Where(item => !item.IsPrepared || item.PendingAction is not null).ToArray())
            {
                if (failedPreparation.Contains(control.Placement.Id))
                {
                    continue;
                }
                try
                {
                    control.Prepare(viewer.Viewport.EffectsManager!, viewer.Viewport.RenderHost!);
                    string? action = control.PendingAction;
                    control.PendingAction = null;
                    if (action is not null)
                    {
                        ((CatoriInterfaces.IKeyframeAnimatable)control).ExecuteKeyframe(action);
                    }
                }
                catch (Exception exception)
                {
                    failedPreparation.Add(control.Placement.Id);
                    Report(control.Placement.Name + ": " + exception.Message);
                }
            }
            StatusChanged?.Invoke();
        }, DispatcherPriority.ContextIdle);
    }

    private void ViewerReady(object sender, RoutedEventArgs e)
    {
        QueuePreparation();
    }

    private void ViewerRendered(object? sender, EventArgs e)
    {
        if (needsPreparation)
        {
            QueuePreparation();
        }
    }

    private void ViewerVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (viewer.IsVisible)
        {
            QueuePreparation();
        }
        else
        {
            PauseAll();
        }
    }

    private void ViewerUnloaded(object sender, RoutedEventArgs e)
    {
        PauseAll();
    }

    private void Report(string message)
    {
        Status = message;
        StatusChanged?.Invoke();
    }

    private void Verify()
    {
        viewer.Dispatcher.VerifyAccess();
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        viewer.Loaded -= ViewerReady;
        viewer.Unloaded -= ViewerUnloaded;
        viewer.IsVisibleChanged -= ViewerVisibilityChanged;
        viewer.Viewport.OnRendered -= ViewerRendered;
        Clear();
        disposed = true;
        needsPreparation = false;
    }
}
