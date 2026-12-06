using System.Collections.ObjectModel;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
using StreetDesignerVisual.Models;
using StreetDesignerVisual.Services;
namespace StreetDesignerVisual.Controllers;
public sealed class StreetNetworkConnectionController : IDisposable
{
    private readonly ModelWorldSharpDXUC world;
    private bool updating;
    public ObservableCollection<StreetNetworkConnection> Connections { get; } = new();
    public bool Enabled
    {
        get;
        set;
    } = true;
    public bool Suspended
    {
        get;
        set;
    }
    public const double SnapDistance = 35;
    public StreetNetworkConnectionController(ModelWorldSharpDXUC world)
    {
        this.world = world;
        world.Models.Changed += ValidateConnections;
    }
    public List<StreetEndpoint> Endpoints()
    {
        return world.Models.Items.SelectMany(instance => StreetEndpointGeometry.Read(world, instance)).ToList();
    }
    public bool Occupied(StreetEndpoint endpoint)
    {
        return Connections.Any(c => c.FromInstanceId == endpoint.InstanceId && c.FromStreetId == endpoint.StreetId && c.FromEnd == endpoint.End || c.ToInstanceId == endpoint.InstanceId && c.ToStreetId == endpoint.StreetId && c.ToEnd == endpoint.End);
    }
    public StreetSnapCandidate? Candidate(Guid movingId)
    {
        if (!Enabled)
        {
            return null;
        }
        var ends = Endpoints().Where(e => !Occupied(e)).ToList();
        return ends.Where(a => a.InstanceId == movingId)
            .SelectMany(a => ends.Where(b => b.InstanceId != movingId && StreetEndpointGeometry.Compatible(a, b)).Select(b => new StreetSnapCandidate(a, b, (a.Position - b.Position).Length)))
            .Where(c => c.Distance <= SnapDistance).OrderBy(c => c.Distance).FirstOrDefault();
    }
    public bool Snap(Guid movingId)
    {
        var candidate = Candidate(movingId);
        if (candidate is null)
        {
            return false;
        }
        var instance = world.Models.Items.Single(m => m.InstanceId == movingId);
        var before = (instance.X, instance.Y, instance.Z, instance.RotationZ);
        updating = true;
        try
        {
            double current = Math.Atan2(candidate.Moving.Outward.Y, candidate.Moving.Outward.X);
            double desired = Math.Atan2(-candidate.Target.Outward.Y, -candidate.Target.Outward.X);
            instance.RotationZ += (desired - current) * 180 / Math.PI;
            var moved = StreetEndpointGeometry.Read(world, instance).Single(e => e.StreetId == candidate.Moving.StreetId && e.End == candidate.Moving.End);
            var delta = candidate.Target.Position - moved.Position;
            instance.X += delta.X;
            instance.Y += delta.Y;
            instance.Z += delta.Z;
            var connection = new StreetNetworkConnection
            {
                FromInstanceId = movingId,
                FromStreetId = candidate.Moving.StreetId,
                FromEnd = candidate.Moving.End,
                ToInstanceId = candidate.Target.InstanceId,
                ToStreetId = candidate.Target.StreetId,
                ToEnd = candidate.Target.End
            };
            // Validate and generate using the existing Studio connection engine.
            var block = ConnectionBlock(connection);
            StreetValidation.Validate(block);
            var generated = StreetPathGeneration.Generate(block, connection.Id, Transform3D.Identity)
                .Where(p => p.StreetPathKey.StartsWith(connection.Id + ":", StringComparison.Ordinal)).ToList();
            Connections.Add(connection);
            StreetPathGeneration.Regenerate(world.Paths, generated, connection.Id, false);
            return true;
        }
        catch (ArgumentException)
        {
            instance.RotationZ = before.RotationZ;
            instance.X = before.X;
            instance.Y = before.Y;
            instance.Z = before.Z;
            return false;
        }
        finally
        {
            updating = false;
            ValidateConnections();
        }
    }
    private StreetDefinition WorldStreet(Guid instanceId, Guid streetId)
    {
        var instance = world.Models.Items.Single(m => m.InstanceId == instanceId);
        var street = StreetDocument.Read(instance.ModelPath).Streets.Single(s => s.Id == streetId);
        var transform = world.Models.GetControl(instanceId).Transform;
        foreach (var point in street.Centerline.Points)
        {
            var p = transform.Transform(point.Position);
            point.X = p.X;
            point.Y = p.Y;
            point.Z = p.Z;
        }
        return street;
    }
    private StreetBlockDefinition ConnectionBlock(StreetNetworkConnection link)
    {
        var block = new StreetBlockDefinition { Name = "Network connection" };
        block.Streets.Add(WorldStreet(link.FromInstanceId, link.FromStreetId));
        block.Streets.Add(WorldStreet(link.ToInstanceId, link.ToStreetId));
        block.Connections.Add(new StreetConnection { Id = link.Id, FromStreetId = link.FromStreetId, FromEnd = link.FromEnd, ToStreetId = link.ToStreetId, ToEnd = link.ToEnd });
        return block;
    }
    public void Disconnect(Guid instanceId)
    {
        foreach (var connection in Connections.Where(c => c.FromInstanceId == instanceId || c.ToInstanceId == instanceId).ToArray())
        {
            Remove(connection);
        }
    }
    private void Remove(StreetNetworkConnection connection)
    {
        Connections.Remove(connection);
        foreach (var path in world.Paths.Items.Where(p => p.StreetInstanceId == connection.Id).ToArray())
        {
            world.Paths.Items.Remove(path);
        }
    }
    private void ValidateConnections()
    {
        if (updating || Suspended || Connections.Count == 0)
        {
            return;
        }
        var endpoints = Endpoints();
        foreach (var link in Connections.ToArray())
        {
            var a = endpoints.FirstOrDefault(e => e.InstanceId == link.FromInstanceId && e.StreetId == link.FromStreetId && e.End == link.FromEnd);
            var b = endpoints.FirstOrDefault(e => e.InstanceId == link.ToInstanceId && e.StreetId == link.ToStreetId && e.End == link.ToEnd);
            if (a is null || b is null || !StreetEndpointGeometry.Compatible(a, b) || (a.Position - b.Position).Length > 0.05 || Vector3D.DotProduct(a.Outward, b.Outward) > -0.999)
            {
                Remove(link);
            }
        }
    }
    public void Restore(IEnumerable<StreetNetworkConnection> connections)
    {
        Connections.Clear();
        foreach (var link in connections)
        {
            Connections.Add(link);
        }
        int count = Connections.Count;
        bool suspended = Suspended;
        Suspended = false;
        ValidateConnections();
        Suspended = suspended;
        if (Connections.Count != count)
        {
            throw new ArgumentException("Saved connection endpoints are not aligned or compatible.");
        }
    }
    public void Dispose()
    {
        world.Models.Changed -= ValidateConnections;
    }
}
