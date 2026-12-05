using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunitySceneRouteRefresh
{
    public static void Refresh(List<WorldModelInstance> models, IReadOnlyDictionary<Guid, Matrix3D> transforms, List<WorldPathDefinition> paths, IEnumerable<CommunityConnection> connections)
    {
        foreach (var model in models.Where(m => StreetDocument.IsStreet(m.ModelPath)))
        {
            var generated = StreetPathGeneration.Generate(StreetDocument.Read(model.ModelPath), model.InstanceId, new MatrixTransform3D(transforms[model.InstanceId]));
            Replace(paths, generated, model.InstanceId);
        }
        var ends = models.Where(m => StreetDocument.IsStreet(m.ModelPath)).SelectMany(m => CommunityEndpointGeometry.Read(StreetDocument.Read(m.ModelPath), m.InstanceId, new MatrixTransform3D(transforms[m.InstanceId]))).ToArray();
        foreach (var link in connections)
        {
            var a = ends.Single(e => e.InstanceId == link.FromInstanceId && e.StreetId == link.FromStreetId && e.End == link.FromEnd);
            var b = ends.Single(e => e.InstanceId == link.ToInstanceId && e.StreetId == link.ToStreetId && e.End == link.ToEnd);
            if (!CommunityEndpointGeometry.Compatible(a, b) || (a.Position - b.Position).Length > .05 || Vector3D.DotProduct(a.Outward, b.Outward) > -.999)
            {
                throw new ArgumentException("The requested spacing cannot preserve an existing connection. Use aligned street rows and columns.");
            }
            Replace(paths, CommunityConnectionRoutes.Generate(link, WorldStreet(models, transforms, a), WorldStreet(models, transforms, b)), link.Id);
        }
    }
    private static StreetDefinition WorldStreet(List<WorldModelInstance> models, IReadOnlyDictionary<Guid, Matrix3D> transforms, CommunityEndpoint endpoint)
    {
        var model = models.Single(m => m.InstanceId == endpoint.InstanceId);
        var street = StreetDocument.Read(model.ModelPath).Streets.Single(s => s.Id == endpoint.StreetId);
        foreach (var point in street.Centerline.Points)
        {
            var p = transforms[model.InstanceId].Transform(point.Position);
            point.X = p.X;
            point.Y = p.Y;
            point.Z = p.Z;
        }
        return street;
    }
    private static void Replace(List<WorldPathDefinition> paths, IEnumerable<WorldPathDefinition> generated, Guid owner)
    {
        using var collection = new WorldPathCollection();
        collection.Load(paths.Where(p => p.StreetInstanceId == owner));
        StreetPathGeneration.Regenerate(collection, generated, owner, false);
        paths.RemoveAll(p => p.StreetInstanceId == owner);
        paths.AddRange(collection.Items);
    }
}
