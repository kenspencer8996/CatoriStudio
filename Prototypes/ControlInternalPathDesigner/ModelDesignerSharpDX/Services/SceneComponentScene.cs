using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX.Model.Scene;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Geometry;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Services;

public sealed class SceneComponentScene : IDisposable
{
    private readonly ModelDesignerSharpDXUC viewer;
    private readonly ModelScene models;
    private readonly ObservableCollection<SceneComponentDefinition> items = new();
    private readonly Dictionary<Guid, SceneComponentControl> controls = new();
    private bool loading;
    public ReadOnlyObservableCollection<SceneComponentDefinition> Items { get; }
    public SceneComponentDefinition? Selected { get; private set; }
    public event Action? Changed;
    public event Action? SelectionChanged;
    public event Action<SceneComponentDefinition>? KioskPurchaseRequested;

    public SceneComponentScene(ModelDesignerSharpDXUC viewer, ModelScene models)
    {
        this.viewer = viewer;
        this.models = models;
        Items = new(items);
        models.Changed += ModelChanged;
        models.StatusChanged += UpdateTransforms;
    }

    public SceneComponentDefinition Add(SceneComponentDefinition data)
    {
        viewer.Dispatcher.VerifyAccess();
        if (data.Id == Guid.Empty || controls.ContainsKey(data.Id) || models.Items.Any(model => model.Id == data.Id))
        {
            throw new ArgumentException("Component IDs must be nonempty and unique.");
        }
        var control = new SceneComponentControl(data);
        viewer.AddObject(control);
        controls.Add(data.Id, control);
        items.Add(data);
        data.PropertyChanged += DefinitionChanged;
        UpdateTransforms();
        Select(data);
        Notify();
        return data;
    }

    public void Load(IEnumerable<SceneComponentDefinition> definitions)
    {
        var data = definitions.ToList();
        if (data.Any(entry => entry.Id == Guid.Empty) || data.Select(entry => entry.Id).Distinct().Count() != data.Count)
        {
            throw new ArgumentException("Component IDs must be nonempty and unique.");
        }
        foreach (var entry in data.Where(entry => entry.ParentId.HasValue))
        {
            var parent = data.FirstOrDefault(candidate => candidate.Id == entry.ParentId);
            bool avatar = models.Items.Any(model => model.Id == entry.ParentId && model.IsAvatar);
            if (entry.Kind != SceneComponentKind.Item || (parent?.Kind is not (SceneComponentKind.Shelf or SceneComponentKind.Counter) && !avatar))
            {
                throw new ArgumentException("An item attachment must reference a shelf, counter or avatar in this scene.");
            }
            if (parent?.Kind == SceneComponentKind.Shelf)
            {
                ShelfGeometry.Surface(parent, entry.Level);
            }
        }
        var prepared = new Dictionary<Guid, SceneComponentControl>();
        try
        {
            foreach (var entry in data)
            {
                if (models.Items.Any(model => model.Id == entry.Id))
                {
                    throw new ArgumentException("Component IDs must be unique across models and components.");
                }
                prepared.Add(entry.Id, new SceneComponentControl(entry));
            }
        }
        catch
        {
            foreach (var control in prepared.Values)
            {
                control.Dispose();
            }
            throw;
        }
        loading = true;
        try
        {
            Clear();
            foreach (var entry in data)
            {
                var control = prepared[entry.Id];
                viewer.AddObject(control);
                controls.Add(entry.Id, control);
                items.Add(entry);
                entry.PropertyChanged += DefinitionChanged;
            }
            UpdateTransforms();
            Select(items.FirstOrDefault());
        }
        finally
        {
            loading = false;
        }
    }

    public bool ActivateKiosk(object? hit)
    {
        var definition = FindHit(hit);
        if (definition is null)
        {
            return false;
        }
        var kiosk = GetControl(definition.Id).Kiosk;
        if (kiosk is null || !kiosk.HandleHit(hit))
        {
            return false;
        }
        KioskPurchaseRequested?.Invoke(definition);
        return true;
    }
    public SceneComponentControl GetControl(Guid id)
    {
        return controls.GetValueOrDefault(id) ?? throw new ArgumentException("Component was not found.");
    }

    public void Select(SceneComponentDefinition? data)
    {
        if (data is not null && !items.Contains(data))
        {
            throw new ArgumentException("The component does not belong to this scene.");
        }
        Selected = data;
        SelectionChanged?.Invoke();
    }

    public SceneComponentDefinition? FindHit(object? hit)
    {
        var node = hit is Element3D element ? element.SceneNode : hit as SceneNode;
        while (node is not null)
        {
            var control = controls.Values.FirstOrDefault(candidate => ReferenceEquals(candidate.SceneNode, node));
            if (control is not null)
            {
                return control.Definition;
            }
            node = node.Parent;
        }
        return null;
    }

    public void PlaceOn(Guid itemId, Guid ownerId, int level, double x = 0, double y = 0)
    {
        var item = GetControl(itemId).Definition;
        if (item.Kind != SceneComponentKind.Item)
        {
            throw new InvalidOperationException("Only portable items can be placed on a surface or carried.");
        }
        if (controls.TryGetValue(ownerId, out var owner))
        {
            var surface = owner.Definition;
            if (surface.Kind is not (SceneComponentKind.Shelf or SceneComponentKind.Counter))
            {
                throw new InvalidOperationException("Drop items onto a shelf, counter or avatar.");
            }
            if (surface.Kind == SceneComponentKind.Shelf)
            {
                ShelfGeometry.Surface(surface, level);
            }
            var bounds = GetControl(itemId).LocalBounds;
            double halfWidth = bounds.SizeX * item.Scale / surface.Scale / 2;
            double halfDepth = bounds.SizeY * item.Scale / surface.Scale / 2;
            if (Math.Abs(x) + halfWidth > surface.Width * 0.44 || Math.Abs(y) + halfDepth > surface.Depth * 0.43)
            {
                throw new InvalidOperationException("The item does not fit on this surface. Move it inward or choose a larger surface.");
            }
            if (items.Any(other => other.Id != item.Id && other.ParentId == ownerId && other.Level == level
                && Math.Abs(other.X - x) < halfWidth + GetControl(other.Id).LocalBounds.SizeX * other.Scale / surface.Scale / 2
                && Math.Abs(other.Y - y) < halfDepth + GetControl(other.Id).LocalBounds.SizeY * other.Scale / surface.Scale / 2))
            {
                throw new InvalidOperationException("That space is occupied by another item.");
            }
            if (surface.Kind == SceneComponentKind.Shelf && level < surface.Levels - 1
                && bounds.SizeZ * item.Scale / surface.Scale > ShelfGeometry.Surface(surface, level + 1) - ShelfGeometry.Surface(surface, level) - surface.Height * 0.024)
            {
                throw new InvalidOperationException("The item is too tall for this shelf level.");
            }
        }
        else
        {
            if (!models.Items.Any(model => model.Id == ownerId && model.IsAvatar))
            {
                throw new InvalidOperationException("The receiving avatar is not in this scene.");
            }
            if (items.Any(other => other.Id != itemId && other.ParentId == ownerId))
            {
                throw new InvalidOperationException("This avatar is already carrying an item. Release it first.");
            }
            x = 0;
            y = 0;
        }
        item.X = x;
        item.Y = y;
        item.Z = 0;
        item.Level = level;
        item.ParentId = ownerId;
        UpdateTransforms();
    }

    public void DropToFloor(Guid id, Point3D floor)
    {
        var item = GetControl(id).Definition;
        item.ParentId = null;
        item.X = floor.X;
        item.Y = floor.Y;
        item.Z = 0;
        UpdateTransforms();
    }

    public void ReleaseCarried(Guid avatarId)
    {
        var avatar = models.GetControl(avatarId);
        foreach (var item in items.Where(item => item.ParentId == avatarId).ToArray())
        {
            var world = GetControl(item.Id).WorldBounds;
            var position = new Point3D(world.X + world.SizeX / 2, world.Y + world.SizeY / 2, 0);
            DropToFloor(item.Id, new Point3D(position.X, position.Y, 0));
        }
    }

    public void UpdateTransforms()
    {
        foreach (var data in items.OrderBy(data => data.ParentId.HasValue))
        {
            var local = new Transform3DGroup();
            double z = data.Z;
            double parentScale = 1;
            Matrix3D parent = Matrix3D.Identity;
            double y = data.Y;
            if (data.ParentId is Guid ownerId)
            {
                if (controls.TryGetValue(ownerId, out var owner))
                {
                    parent = owner.Transform.Value;
                    parentScale = owner.Definition.Scale;
                    z += owner.Definition.Kind == SceneComponentKind.Shelf ? ShelfGeometry.Surface(owner.Definition, Math.Min(data.Level, owner.Definition.Levels - 1)) : owner.Definition.Height;
                }
                else if (models.Items.Any(model => model.Id == ownerId))
                {
                    var avatar = models.GetControl(ownerId);
                    parent = avatar.Transform.Value;
                    parentScale = avatar.Placement.Scale;
                    var inverse = parent;
                    inverse.Invert();
                    var bounds = new MatrixTransform3D(inverse).TransformBounds(avatar.MotionBounds);
                    if (!bounds.IsEmpty)
                    {
                        z += bounds.Z + bounds.SizeZ * 0.65;
                        y -= bounds.SizeY / 2 + GetControl(data.Id).LocalBounds.SizeY * data.Scale / parentScale / 2;
                    }
                }
                else
                {
                    continue;
                }
            }
            double localScale = data.Scale / parentScale;
            double x = data.X;
            if (data.Kind == SceneComponentKind.Item)
            {
                var bounds = GetControl(data.Id).LocalBounds;
                z -= bounds.Z * localScale;
                x -= (bounds.X + bounds.SizeX / 2) * localScale;
                y -= (bounds.Y + bounds.SizeY / 2) * localScale;
            }
            local.Children.Add(new ScaleTransform3D(localScale, localScale, localScale));
            local.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), data.Rotation)));
            local.Children.Add(new TranslateTransform3D(x, y, z));
            var matrix = local.Value;
            matrix.Append(parent);
            controls[data.Id].Transform = new MatrixTransform3D(matrix);
        }
    }

    private void ModelChanged()
    {
        foreach (var item in items.Where(item => item.ParentId.HasValue && !controls.ContainsKey(item.ParentId.Value) && !models.Items.Any(model => model.Id == item.ParentId && model.IsAvatar)).ToArray())
        {
            var world = GetControl(item.Id).WorldBounds;
            var position = new Point3D(world.X + world.SizeX / 2, world.Y + world.SizeY / 2, 0);
            DropToFloor(item.Id, position);
        }
        UpdateTransforms();
    }

    private void DefinitionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is SceneComponentDefinition kioskData && controls[kioskData.Id].Kiosk is { } kiosk)
        {
            kiosk.SetDestination(kioskData.Destination);
            kiosk.SetCost(kioskData.Cost);
        }
        if (sender is SceneComponentDefinition data && e.PropertyName is nameof(SceneComponentDefinition.Variant) or nameof(SceneComponentDefinition.Width) or nameof(SceneComponentDefinition.Depth) or nameof(SceneComponentDefinition.Height) or nameof(SceneComponentDefinition.Levels))
        {
            if (data.Kind == SceneComponentKind.Shelf && e.PropertyName == nameof(SceneComponentDefinition.Levels))
            {
                var removedLevels = items.Where(item => item.ParentId == data.Id && item.Level >= data.Levels)
                    .Select(item => (item.Id, Bounds: GetControl(item.Id).WorldBounds)).ToArray();
                foreach (var item in removedLevels)
                {
                    DropToFloor(item.Id, new Point3D(item.Bounds.X + item.Bounds.SizeX / 2, item.Bounds.Y + item.Bounds.SizeY / 2, 0));
                }
            }
            controls[data.Id].Rebuild();
        }
        UpdateTransforms();
        Notify();
    }

    private void Notify()
    {
        if (!loading)
        {
            Changed?.Invoke();
        }
    }

    public void Remove(Guid id)
    {
        foreach (var item in items.Where(item => item.ParentId == id).ToArray())
        {
            var world = GetControl(item.Id).WorldBounds;
            var position = new Point3D(world.X + world.SizeX / 2, world.Y + world.SizeY / 2, 0);
            DropToFloor(item.Id, position);
        }
        var data = GetControl(id).Definition;
        data.PropertyChanged -= DefinitionChanged;
        var control = controls[id];
        viewer.RemoveObject(control);
        control.Dispose();
        controls.Remove(id);
        items.Remove(data);
        if (Selected == data)
        {
            Select(null);
        }
        Notify();
    }

    public void Clear()
    {
        foreach (var data in items.OrderByDescending(data => data.ParentId.HasValue).ToArray())
        {
            Remove(data.Id);
        }
    }

    public void Dispose()
    {
        models.Changed -= ModelChanged;
        models.StatusChanged -= UpdateTransforms;
        Clear();
    }
}
