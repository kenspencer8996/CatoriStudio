using System.Collections.ObjectModel;
using System.ComponentModel;
using HelixToolkit.SharpDX.Model.Scene;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Services;

public sealed partial class ModelWorld : IDisposable
{
    private readonly ModelDesignerSharpDXUC viewer;
    internal System.Windows.FrameworkElement AnimationContext => viewer;
    private readonly ObservableCollection<WorldModelInstance> items = new();
    private readonly Dictionary<Guid, ModelInstanceControl> instances = new();
    private bool loading;
    public ReadOnlyObservableCollection<WorldModelInstance> Items { get; }
    public WorldModelInstance? Selected { get; private set; }
    public event Action? Changed;
    public event Action? Removing;
    public event Action? SelectionChanged;
    public event Action? TransformChanged;
    public event Action<WorldModelInstance>? KioskPurchaseRequested;
    public ModelWorld(ModelDesignerSharpDXUC viewer)
    {
        this.viewer = viewer;
        Items = new(items);
    }
    public void Add(WorldModelInstance data)
    {
        Add(data, true);
    }
    public void Add(WorldModelInstance data, bool applyAssetDefault)
    {
        Add(data, applyAssetDefault, applyAssetDefault);
    }
    public void Add(WorldModelInstance data, bool applyAssetDefault, bool applyAttachmentDefaults)
    {
        if (applyAssetDefault)
        {
            ModelDesignerSharpDX.InternalPaths.ControlInternalPathDefaults.ApplyToNew(data);
        }
        if (applyAttachmentDefaults)
        {
            AttachmentPointDefaults.ApplyToNew(data);
        }
        viewer.Dispatcher.VerifyAccess();
        if (data.InstanceId == Guid.Empty || instances.ContainsKey(data.InstanceId))
        {
            throw new ArgumentException("World instance IDs must be nonempty and unique.");
        }
        AttachmentPointDocument.Validate(data.AttachmentPoints);
        var control = new ModelInstanceControl(data);
        BindKiosk(control);
        control.PoseChanged += RefreshLiveAttachments;
        instances.Add(data.InstanceId, control);
        viewer.AddObject(control);
        data.PropertyChanged += InstanceChanged;
        items.Add(data);
        RefreshAttachments();
        Select(data);
        Notify();
    }
    public void ReplaceAsset(Guid id, string path)
    {
        var old = GetControl(id);
        var data = old.Definition;
        string previousPath = data.ModelPath;
        ModelInstanceControl replacement;
        try
        {
            data.ModelPath = path;
            replacement = new ModelInstanceControl(data);
        }
        catch
        {
            data.ModelPath = previousPath;
            throw;
        }
        BindKiosk(replacement);
        replacement.PoseChanged += RefreshLiveAttachments;
        viewer.RemoveObject(old);
        instances[id] = replacement;
        viewer.AddObject(replacement);
        old.PoseChanged -= RefreshLiveAttachments;
        old.Actions.Dispose();
        old.Dispose();
        RefreshAttachments();
        SelectionChanged?.Invoke();
        TransformChanged?.Invoke();
        Notify();
    }
    public void Load(IEnumerable<WorldModelInstance> data)
    {
        var entries = data.ToList();
        if (entries.Select(entry => entry.InstanceId).Distinct().Count() != entries.Count || entries.Any(entry => entry.InstanceId == Guid.Empty))
        {
            throw new ArgumentException("World instance IDs must be nonempty and unique.");
        }
        WorldAttachment.Validate(entries);
        // Import before replacing the active world, preserving it when an asset is unavailable.
        var prepared = new List<ModelInstanceControl>();
        try
        {
            foreach (var entry in entries)
            {
                prepared.Add(new ModelInstanceControl(entry));
            }
        }
        catch
        {
            foreach (var control in prepared)
            {
                control.Dispose();
            }
            throw;
        }
        loading = true;
        try
        {
            Clear();
            foreach (var control in prepared)
            {
                var entry = control.Definition;
                BindKiosk(control);
        control.PoseChanged += RefreshLiveAttachments;
                instances.Add(entry.InstanceId, control);
                viewer.AddObject(control);
                entry.PropertyChanged += InstanceChanged;
                items.Add(entry);
            }
            RefreshAttachments();
            Select(items.FirstOrDefault());
        }
        finally
        {
            loading = false;
        }
    }
    public ModelInstanceControl GetControl(Guid id)
    {
        return instances.GetValueOrDefault(id) ?? throw new ArgumentException("World model was not found.");
    }
    public WorldModelInstance? FindHit(object? hit)
    {
        var node = hit is Element3D element ? element.SceneNode : hit as SceneNode;
        while (node is not null)
        {
            var control = instances.Values.FirstOrDefault(instance => ReferenceEquals(instance.SceneNode, node));
            if (control is not null)
            {
                return control.Definition;
            }
            node = node.Parent;
        }
        return null;
    }
    private void RefreshLiveAttachments(Guid instanceId)
    {
        RefreshAttachments(instanceId, true);
    }
    private void BindKiosk(ModelInstanceControl control)
    {
        if (control.Kiosk is not null)
        {
            control.Kiosk.PurchaseRequested += (_, _) => KioskPurchaseRequested?.Invoke(control.Definition);
        }
    }
    public bool ActivateKiosk(object? hit)
    {
        var model = FindHit(hit);
        return model is not null && GetControl(model.InstanceId).Kiosk?.HandleHit(hit) == true;
    }
    public void Select(WorldModelInstance? data)
    {
        if (data is not null && !items.Contains(data))
        {
            throw new ArgumentException("Select an instance in this world.");
        }
        Selected = data;
        SelectionChanged?.Invoke();
    }
    private void InstanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is WorldModelInstance data)
        {
            RefreshAttachments(data.InstanceId);
        }
        TransformChanged?.Invoke();
        Notify();
    }
    public void NotifyChanged() => Notify();
    private void Notify()
    {
        if (!loading)
        {
            Changed?.Invoke();
        }
    }
    public void Remove(Guid id)
    {
        foreach (var child in items.Where(item => item.ParentInstanceId == id).ToArray())
        {
            DetachFromBuilding(child.InstanceId);
        }
        Removing?.Invoke();
        var control = GetControl(id);

        control.PoseChanged -= RefreshLiveAttachments;
        control.Definition.PropertyChanged -= InstanceChanged;
        viewer.RemoveObject(control);
        control.Actions.Dispose();
        control.Dispose();
        instances.Remove(id);
        items.Remove(control.Definition);
        if (Selected == control.Definition)
        {
            Select(null);
        }
        Notify();
    }
    public void Clear()
    {
        foreach (var data in items.ToArray())
        {
            Remove(data.InstanceId);
        }
    }
    public void Dispose()
    {
        loading = true;
        try
        {
            Clear();
        }
        finally
        {
            loading = false;
        }
    }
}
