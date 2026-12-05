using System.Windows;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityInsertedJunction
{
    public static WorldModelInstance Build(CommunitySceneSnapshot scene, CommunityStreetHit hit, StreetBlockDefinition template, Point3D click)
    {
        double angle = Math.Atan2(hit.Direction.Y, hit.Direction.X) * 180 / Math.PI;
        var normal = new Vector3D(-hit.Direction.Y, hit.Direction.X, 0);
        if (Vector3D.DotProduct(click - hit.Position, normal) < -.001)
        {
            angle += 180;
        }
        foreach (double orientation in template.Streets.Count == 3 ? new[] { angle, angle + 180 } : new[] { angle })
        {
            var host = SceneWorldDocument.ReadModels(scene.Document).Single(m => m.InstanceId == hit.InstanceId);
            var original = StreetDocument.Read(host.ModelPath);
            var block = StreetDocument.Clone(template, true);
            block.Name = template.Name;
            block.LayoutRole = original.LayoutRole == "Outside" ? "Outside" : "";
            for (int i = 0; i < block.Streets.Count; i++)
            {
                var arm = block.Streets[i];
                arm.Centerline.Points[0].X *= .3;
                arm.Centerline.Points[0].Y *= .3;
                var replacement = StreetDocument.Read(host.ModelPath).Streets.Single();
                replacement.Id = arm.Id;
                replacement.Name = arm.Name;
                replacement.Centerline = arm.Centerline;
                replacement.CulDeSac = false;
                replacement.Curved = false;
                block.Streets[i] = replacement;
            }
            var transform = Transform(hit.Position, orientation);
            var points = StreetLayout.Information(block).Boundaries.Values.SelectMany(p => p).Select(transform.Transform).ToArray();
            var bounds = new Rect(points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X) - points.Min(p => p.X), points.Max(p => p.Y) - points.Min(p => p.Y));
            if (scene.Geometry.Where(p => p.Key != hit.InstanceId).Any(p => CommunityLotGenerator.Overlaps(bounds, new Rect(p.Value.Bounds.X, p.Value.Bounds.Y, p.Value.Bounds.SizeX, p.Value.Bounds.SizeY))))
            {
                continue;
            }
            return new WorldModelInstance { Name = block.Name, ModelPath = StreetDocument.Encode(block), SourceYUp = false, X = hit.Position.X, Y = hit.Position.Y, Z = hit.Position.Z, RotationZ = orientation };
        }
        throw new ArgumentException("The junction would overlap a nearby lot, building or street. Choose a clearer position or move the obstruction.");
    }
    public static Matrix3D Transform(Point3D point, double angle)
    {
        var matrix = Matrix3D.Identity;
        matrix.Rotate(new Quaternion(new Vector3D(0, 0, 1), angle));
        matrix.Translate(new Vector3D(point.X, point.Y, point.Z));
        return matrix;
    }
}
