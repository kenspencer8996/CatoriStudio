using System.Collections.Specialized;
using ModelDesignerSharpDX.Views;
namespace CommunityDesigner.Services;
/// <summary>Deletes owned routes, including edited routes, when their component is removed.</summary>
public sealed class CommunityComponentOwnership : IDisposable
{
    private readonly ModelWorldSharpDXUC world;
    private readonly Dictionary<Guid, Guid> pathOwners = new();
    private readonly Dictionary<Guid, Guid> accessoryOwners = new();
    private bool updating;
    public CommunityComponentOwnership(ModelWorldSharpDXUC world)
    {
        this.world = world;
        world.Models.Changed += Synchronize;
        world.Models.SelectionChanged += TrackOwners;
        world.Paths.Items.CollectionChanged += PathsChanged;
    }
    private void PathsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Collection notifications are only for ownership tracking. Removal happens
        // after ModelWorld finishes changing its collections, avoiding reentrancy.
        foreach (var path in world.Paths.Items)
        {
            if (path.StreetInstanceId is Guid owner && world.Models.Items.Any(m => m.InstanceId == owner))
            {
                pathOwners[path.PathId] = owner;
            }
            else if (path.StreetInstanceId is null && pathOwners.TryGetValue(path.PathId, out var previousOwner) && world.Models.Items.Any(m => m.InstanceId == previousOwner))
            {
                pathOwners.Remove(path.PathId);
            }
        }
    }
    private void TrackOwners()
    {
        foreach (var accessory in world.Models.Items.Where(m => m.ParentInstanceId != Guid.Empty))
        {
            var parent = world.Models.Items.FirstOrDefault(m => m.InstanceId == accessory.ParentInstanceId);
            if (parent is not null && (ModelDesignerSharpDX.Services.StreetDocument.IsStreet(parent.ModelPath) || ModelDesignerSharpDX.Services.BuildingDocument.IsBuilding(parent.ModelPath) || ModelDesignerSharpDX.Services.IndustrialLotDocument.IsLot(parent.ModelPath)))
            {
                accessoryOwners[accessory.InstanceId] = parent.InstanceId;
            }
        }
    }
    private void Synchronize()
    {
        if (updating)
        {
            return;
        }
        updating = true;
        try
        {
            TrackOwners();
            bool removed;
            do
            {
                removed = false;
                foreach (var owned in accessoryOwners.ToArray())
                {
                    if (!world.Models.Items.Any(m => m.InstanceId == owned.Value) && world.Models.Items.Any(m => m.InstanceId == owned.Key))
                    {
                        world.Models.Remove(owned.Key);
                        accessoryOwners.Remove(owned.Key);
                        removed = true;
                    }
                }
            }
            while (removed);
            var instances = world.Models.Items.Select(m => m.InstanceId).ToHashSet();
            foreach (var id in accessoryOwners.Keys.Where(id => !world.Models.Items.Any(m => m.InstanceId == id)).ToArray())
            {
                accessoryOwners.Remove(id);
            }
            foreach (var path in world.Paths.Items.ToArray())
            {
                if (pathOwners.TryGetValue(path.PathId, out var owner) && !instances.Contains(owner))
                {
                    world.Paths.Items.Remove(path);
                }
                else if (path.StreetInstanceId is Guid id && instances.Contains(id))
                {
                    pathOwners[path.PathId] = id;
                }
            }
            var paths = world.Paths.Items.Select(p => p.PathId).ToHashSet();
            foreach (var id in pathOwners.Keys.Where(id => !paths.Contains(id)).ToArray())
            {
                pathOwners.Remove(id);
            }
        }
        finally
        {
            updating = false;
        }
    }
    public void Dispose()
    {
        world.Models.Changed -= Synchronize;
        world.Models.SelectionChanged -= TrackOwners;
        world.Paths.Items.CollectionChanged -= PathsChanged;
    }
}
