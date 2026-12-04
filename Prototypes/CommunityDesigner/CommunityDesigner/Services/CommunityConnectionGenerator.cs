using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityConnectionGenerator
{
    public static void Generate(CommunityGenerationPlan plan)
    {
        var ends = plan.Streets.SelectMany(s => CommunityEndpointGeometry.Read(s.Definition, s.Instance.InstanceId, new TranslateTransform3D(s.Instance.X, s.Instance.Y, 0)));
        foreach (var group in ends.GroupBy(e => (Math.Round(e.Position.X, 3), Math.Round(e.Position.Y, 3), Math.Round(e.Position.Z, 3))))
        {
            var endpoints = group.ToArray();
            if (endpoints.Length == 1)
            {
                continue;
            }
            if (endpoints.Length != 2 || !CommunityEndpointGeometry.Compatible(endpoints[0], endpoints[1]) || Vector3D.DotProduct(endpoints[0].Outward, endpoints[1].Outward) > -.999)
            {
                throw new ArgumentException("Generated street endpoints are not compatible.");
            }
            var a = endpoints[0];
            var b = endpoints[1];
            var link = new CommunityConnection { FromInstanceId = a.InstanceId, FromStreetId = a.StreetId, FromEnd = a.End, ToInstanceId = b.InstanceId, ToStreetId = b.StreetId, ToEnd = b.End };
            plan.Connections.Add(link);
            plan.Paths.AddRange(CommunityConnectionRoutes.Generate(link, WorldStreet(plan, a), WorldStreet(plan, b)));
        }
    }
    private static StreetDefinition WorldStreet(CommunityGenerationPlan plan, CommunityEndpoint endpoint)
    {
        var model = plan.Streets.Single(s => s.Instance.InstanceId == endpoint.InstanceId).Instance;
        var street = StreetDocument.Read(model.ModelPath).Streets.Single(s => s.Id == endpoint.StreetId);
        foreach (var point in street.Centerline.Points)
        {
            point.X += model.X;
            point.Y += model.Y;
        }
        return street;
    }
}
