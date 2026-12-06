using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldOwnedPathController : IDisposable
{
    private readonly ModelWorldSharpDXUC view;
    private ModelWorld? world;
    private readonly Dictionary<Guid, Matrix3D> transforms = new();
    public WorldOwnedPathController(ModelWorldSharpDXUC view)
    {
        this.view = view;
        Bind();
    }
    public void Bind()
    {
        Dispose();
        world = view.Models;
        world.Changed += Track;
        world.TransformChanged += Synchronize;
        Track();
    }
    public void Add(WorldModelInstance model)
    {
        EnsurePath(model);
    }
    public WorldPathDefinition? EnsurePath(WorldModelInstance model)
    {
        var existing = view.Paths.Items.FirstOrDefault(path => path.OwnerInstanceId == model.InstanceId);
        if (existing is not null)
        {
            return existing;
        }
        var control = view.Models.GetControl(model.InstanceId);
        var provider = control.Children.OfType<IWorldPathProvider>().FirstOrDefault();
        if (provider is null)
        {
            return null;
        }
        var path = new WorldPathDefinition { Name = WorldControlPathNames.Next(model.Name, view.Paths.Items.Select(path => path.Name)), AutoNameFromControl = true, OwnerInstanceId = model.InstanceId };
        foreach (var point in provider.Centerline)
        {
            var position = control.Transform.Transform(point);
            path.Points.Add(new WorldPathPoint { X = position.X, Y = position.Y, Z = position.Z });
        }
        view.Paths.Items.Add(path);
        transforms[model.InstanceId] = control.Transform.Value;
        return path;
    }
    public void AddSelected()
    {
        if (!view.IsEditing || !view.AllowModelManipulation || view.Models.Selected is not { } model)
        {
            return;
        }
        var path = EnsurePath(model);
        if (path is not null)
        {
            view.WorldPathSelector.SelectedItem = path;
            view.OpenPathsPanel();
            view.WorldStatusText.Text = "Conveyor centerline ready. Assign the object to move along this path.";
        }
    }
    private void Track()
    {
        foreach (var model in view.Models.Items)
        {
            transforms.TryAdd(model.InstanceId, view.Models.GetControl(model.InstanceId).Transform.Value);
        }
        foreach (var id in transforms.Keys.Where(id => !view.Models.Items.Any(m => m.InstanceId == id)).ToArray())
        {
            foreach (var path in view.Paths.Items.Where(p => p.OwnerInstanceId == id).ToArray())
            {
                view.Paths.Items.Remove(path);
            }
            transforms.Remove(id);
        }
    }
    private void Synchronize()
    {
        foreach (var model in view.Models.Items)
        {
            var current = view.Models.GetControl(model.InstanceId).Transform.Value;
            if (transforms.TryGetValue(model.InstanceId, out var previous) && previous != current && previous.HasInverse)
            {
                previous.Invert();
                var delta = Matrix3D.Multiply(previous, current);
                transforms[model.InstanceId] = current;
                foreach (var path in view.Paths.Items.Where(p => p.OwnerInstanceId == model.InstanceId))
                {
                    foreach (var point in path.Points)
                    {
                        var moved = delta.Transform(point.Position);
                        point.X = moved.X;
                        point.Y = moved.Y;
                        point.Z = moved.Z;
                    }
                }
            }
            transforms[model.InstanceId] = current;
        }
    }
    public void Dispose()
    {
        if (world is not null)
        {
            world.Changed -= Track;
            world.TransformChanged -= Synchronize;
        }
        transforms.Clear();
    }
}
