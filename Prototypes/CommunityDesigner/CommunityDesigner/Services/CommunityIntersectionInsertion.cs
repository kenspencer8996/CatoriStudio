using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityIntersectionInsertion
{
    public static string Insert(CommunitySceneSnapshot source, CommunityStreetHit hit, WorldModelInstance junction)
    {
        if (hit.Distance < 100 || hit.Length - hit.Distance < 100)
        {
            throw new ArgumentException("Place the junction at least 100 feet from each end of this street, leaving room for the split segments.");
        }
        var models = SceneWorldDocument.ReadModels(source.Document);
        var original = models.Single(m => m.InstanceId == hit.InstanceId);
        var first = StreetDocument.Read(original.ModelPath);
        var second = StreetDocument.Clone(first, true);
        second.Name = original.Name + " / split";
        var matrix = source.Geometry[original.InstanceId].Transform;
        var inverse = matrix;
        inverse.Invert();
        var firstEnd = inverse.Transform(hit.Position - hit.Direction * 90);
        var secondStart = inverse.Transform(hit.Position + hit.Direction * 90);
        Set(first.Streets[0].Centerline.Points[^1], firstEnd);
        Set(second.Streets[0].Centerline.Points[0], secondStart);
        first.Streets[0].CulDeSac = false;
        original.ModelPath = StreetDocument.Encode(first);
        var continuation = new WorldModelInstance { Name = second.Name, ModelPath = StreetDocument.Encode(second), SourceYUp = false, X = original.X, Y = original.Y, Z = original.Z, RotationZ = original.RotationZ, AttachmentTransform = original.AttachmentTransform.ToArray() };
        models.Add(continuation);
        models.Add(junction);
        var metadata = CommunityDocument.Read(source.Document);
        foreach (var link in metadata.Connections)
        {
            if (link.FromInstanceId == original.InstanceId && link.FromEnd)
            {
                link.FromInstanceId = continuation.InstanceId;
                link.FromStreetId = second.Streets[0].Id;
            }
            if (link.ToInstanceId == original.InstanceId && link.ToEnd)
            {
                link.ToInstanceId = continuation.InstanceId;
                link.ToStreetId = second.Streets[0].Id;
            }
        }
        foreach (var lot in models.Where(m => IndustrialLotDocument.IsLot(m.ModelPath)))
        {
            var definition = IndustrialLotDocument.Read(lot.ModelPath);
            if (definition.FrontageStreetInstanceId == original.InstanceId && Vector3D.DotProduct(new Point3D(lot.X, lot.Y, lot.Z) - hit.Start, hit.Direction) > hit.Distance)
            {
                definition.FrontageStreetInstanceId = continuation.InstanceId;
                lot.ModelPath = IndustrialLotDocument.Encode(definition);
            }
        }
        foreach (var child in models.Where(m => m.ParentInstanceId == original.InstanceId))
        {
            var bounds = source.Geometry[child.InstanceId].Bounds;
            if (Vector3D.DotProduct(new Point3D(bounds.X + bounds.SizeX / 2, bounds.Y + bounds.SizeY / 2, bounds.Z) - hit.Start, hit.Direction) > hit.Distance)
            {
                child.ParentInstanceId = continuation.InstanceId;
            }
        }
        var matrices = source.Geometry.ToDictionary(p => p.Key, p => p.Value.Transform);
        matrices[continuation.InstanceId] = matrix;
        matrices[junction.InstanceId] = CommunityInsertedJunction.Transform(new Point3D(junction.X, junction.Y, junction.Z), junction.RotationZ);
        var endpoints = models.Where(m => StreetDocument.IsStreet(m.ModelPath)).SelectMany(m => CommunityEndpointGeometry.Read(StreetDocument.Read(m.ModelPath), m.InstanceId, new MatrixTransform3D(matrices[m.InstanceId])));
        metadata.Connections.AddRange(CommunityEndpointConnections.Match(endpoints, metadata.Connections));
        var paths = WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(source.Document));
        foreach (var path in paths.Where(p => p.StreetInstanceId == original.InstanceId && (p.Keyframes.Count > 0 || StreetPathGeneration.Fingerprint(p) != p.StreetGeneratedFingerprint)))
        {
            // Preserve authored full-length routes as editable independent paths, as native street removal does.
            path.StreetInstanceId = null;
            path.StreetPathKey = "";
        }
        CommunitySceneRouteRefresh.Refresh(models, matrices, paths, metadata.Connections);
        return CommunityDocument.Write(SceneWorldDocument.Write(source.Document, models, paths), metadata.Connections, metadata.SnappingEnabled, metadata.Name);
    }
    private static void Set(WorldPathPoint point, Point3D value)
    {
        point.X = value.X;
        point.Y = value.Y;
        point.Z = value.Z;
    }
}
