using System.Collections.ObjectModel;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
using CommunityDesigner.Models;
using CommunityDesigner.Services;
namespace CommunityDesigner.Controllers;
public sealed class CommunityConnectionController : IDisposable
{
    private readonly ModelWorldSharpDXUC world;
    private bool updating;
    public ObservableCollection<CommunityConnection> Connections { get; } = new();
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
    public CommunityConnectionController(ModelWorldSharpDXUC world)
    {
        this.world = world;
        world.Models.Changed += ValidateConnections;
    }
    public List<CommunityEndpoint> Endpoints()
    {
        return world.Models.Items.SelectMany(instance => CommunityEndpointGeometry.Read(world, instance)).ToList();
    }
    public bool Occupied(CommunityEndpoint endpoint)
    {
        return Connections.Any(c => c.FromInstanceId == endpoint.InstanceId && c.FromStreetId == endpoint.StreetId && c.FromEnd == endpoint.End || c.ToInstanceId == endpoint.InstanceId && c.ToStreetId == endpoint.StreetId && c.ToEnd == endpoint.End);
    }
    public CommunitySnapCandidate? Candidate(Guid movingId)
    {
        if (!Enabled)
        {
            return null;
        }
        var ends = Endpoints().Where(e => !Occupied(e)).ToList();
        return ends.Where(a => a.InstanceId == movingId)
            .SelectMany(a => ends.Where(b => b.InstanceId != movingId && CommunityEndpointGeometry.Compatible(a, b)).Select(b => new CommunitySnapCandidate(a, b, (a.Position - b.Position).Length)))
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
            var moved = CommunityEndpointGeometry.Read(world, instance).Single(e => e.StreetId == candidate.Moving.StreetId && e.End == candidate.Moving.End);
            var delta = candidate.Target.Position - moved.Position;
            instance.X += delta.X;
            instance.Y += delta.Y;
            instance.Z += delta.Z;
            var connection = new CommunityConnection
            {
                FromInstanceId = movingId,
                FromStreetId = candidate.Moving.StreetId,
                FromEnd = candidate.Moving.End,
                ToInstanceId = candidate.Target.InstanceId,
                ToStreetId = candidate.Target.StreetId,
                ToEnd = candidate.Target.End
            };
            // Validate and generate using the existing Studio connection engine.
            var generated = CommunityConnectionRoutes.Generate(connection, WorldStreet(connection.FromInstanceId, connection.FromStreetId), WorldStreet(connection.ToInstanceId, connection.ToStreetId));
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
    public int ConnectAligned()
    {
        ValidateConnections();
        var links = CommunityEndpointConnections.Match(Endpoints(), Connections);
        // Generate/validate before recording links so an invalid pair cannot leave partial metadata.
        foreach (var link in links)
        {
            var generated = CommunityConnectionRoutes.Generate(link, WorldStreet(link.FromInstanceId, link.FromStreetId), WorldStreet(link.ToInstanceId, link.ToStreetId));
            StreetPathGeneration.Regenerate(world.Paths, generated, link.Id, false);
            Connections.Add(link);
        }
        return links.Count;
    }
    public void RefreshRoutes()
    {
        ValidateConnections();
        foreach (var link in Connections)
        {
            var generated = CommunityConnectionRoutes.Generate(link, WorldStreet(link.FromInstanceId, link.FromStreetId), WorldStreet(link.ToInstanceId, link.ToStreetId));
            StreetPathGeneration.Regenerate(world.Paths, generated, link.Id, false);
        }
    }
    public void Disconnect(Guid instanceId)
    {
        foreach (var connection in Connections.Where(c => c.FromInstanceId == instanceId || c.ToInstanceId == instanceId).ToArray())
        {
            Remove(connection);
        }
    }
    private void Remove(CommunityConnection connection)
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
            if (a is null || b is null || !CommunityEndpointGeometry.Compatible(a, b) || (a.Position - b.Position).Length > 0.05 || Vector3D.DotProduct(a.Outward, b.Outward) > -0.999)
            {
                Remove(link);
            }
        }
    }
    public void Restore(IEnumerable<CommunityConnection> connections)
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
