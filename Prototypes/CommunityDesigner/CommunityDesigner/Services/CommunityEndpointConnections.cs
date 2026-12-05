using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityEndpointConnections
{
    public static List<CommunityConnection> Match(IEnumerable<CommunityEndpoint> endpoints, IEnumerable<CommunityConnection> existing)
    {
        var occupied = existing.SelectMany(c => new[] { (c.FromInstanceId, c.FromStreetId, c.FromEnd), (c.ToInstanceId, c.ToStreetId, c.ToEnd) }).ToHashSet();
        var free = endpoints.Where(e => !occupied.Contains((e.InstanceId, e.StreetId, e.End))).ToArray();
        var result = new List<CommunityConnection>();
        foreach (var a in free)
        {
            if (occupied.Contains((a.InstanceId, a.StreetId, a.End)))
            {
                continue;
            }
            var matches = free.Where(b => !occupied.Contains((b.InstanceId, b.StreetId, b.End)) && CommunityEndpointGeometry.Compatible(a, b) && (a.Position - b.Position).Length < .05 && Vector3D.DotProduct(a.Outward, b.Outward) < -.999).ToArray();
            if (matches.Length != 1)
            {
                continue;
            }
            var b = matches[0];
            // Ambiguous three-way contacts need an explicit intersection, never an arbitrary pair.
            if (free.Count(c => CommunityEndpointGeometry.Compatible(b, c) && (b.Position - c.Position).Length < .05 && Vector3D.DotProduct(b.Outward, c.Outward) < -.999) != 1)
            {
                continue;
            }
            result.Add(new CommunityConnection { FromInstanceId = a.InstanceId, FromStreetId = a.StreetId, FromEnd = a.End, ToInstanceId = b.InstanceId, ToStreetId = b.StreetId, ToEnd = b.End });
            occupied.Add((a.InstanceId, a.StreetId, a.End));
            occupied.Add((b.InstanceId, b.StreetId, b.End));
        }
        return result;
    }
}
