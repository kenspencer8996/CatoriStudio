using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityEndpointGeometry
{
    public static List<CommunityEndpoint> Read(ModelWorldSharpDXUC world, WorldModelInstance instance)
    {
        var endpoints = new List<CommunityEndpoint>();
        if (!StreetDocument.IsStreet(instance.ModelPath) || instance.ScaleX != 1 || instance.ScaleY != 1 || instance.ScaleZ != 1 || instance.RotationX != 0 || instance.RotationY != 0)
        {
            return endpoints;
        }
        return Read(StreetDocument.Read(instance.ModelPath), instance.InstanceId, world.Models.GetControl(instance.InstanceId).Transform);
    }
    public static List<CommunityEndpoint> Read(StreetBlockDefinition block, Guid instanceId, Transform3D transform)
    {
        var endpoints = new List<CommunityEndpoint>();
        foreach (var street in block.Streets)
        {
            var path = StreetLayout.Sample(street);
            foreach (bool end in new[] { false, true })
            {
                bool internalConnection = block.Connections.Any(c => c.Kind is "Intersection" or "T-intersection" && (c.FromStreetId == street.Id && c.FromEnd == end || c.ToStreetId == street.Id && c.ToEnd == end));
                if (internalConnection || end && street.CulDeSac)
                {
                    continue;
                }
                int index = end ? path.Points.Count - 1 : 0;
                var outward = transform.Transform(StreetLayout.Tangent(path, index) * (end ? 1 : -1));
                outward.Normalize();
                endpoints.Add(new CommunityEndpoint(instanceId, street.Id, end, transform.Transform(path.Points[index].Position), outward, street.Width, street.Lanes, street.LaneWidth, street.ShoulderWidth, street.SidewalkWidth, street.SidewalkSides, StreetLayout.SidewalkInner(street), street.TrafficDirection));
            }
        }
        return endpoints;
    }
    public static bool Compatible(CommunityEndpoint a, CommunityEndpoint b)
    {
        return a.InstanceId != b.InstanceId && Math.Abs(a.Position.Z - b.Position.Z) < 0.5
            && Math.Abs(a.Width - b.Width) < 0.01 && a.Lanes == b.Lanes && Math.Abs(a.LaneWidth - b.LaneWidth) < 0.01
            && Math.Abs(a.Shoulder - b.Shoulder) < 0.01 && Math.Abs(a.SidewalkWidth - b.SidewalkWidth) < 0.01
            && Math.Abs(a.SidewalkSetback - b.SidewalkSetback) < 0.01
            && a.SidewalkSides == b.SidewalkSides && a.TrafficDirection == "Two-way" && b.TrafficDirection == "Two-way";
    }
}
