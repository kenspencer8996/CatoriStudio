using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityStreetHitTest
{
    public static CommunityStreetHit? Find(CommunitySceneSnapshot scene, Point3D position)
    {
        var hits = new List<CommunityStreetHit>();
        foreach (var model in SceneWorldDocument.ReadModels(scene.Document).Where(m => StreetDocument.IsStreet(m.ModelPath)))
        {
            var block = StreetDocument.Read(model.ModelPath);
            var matrix = scene.Geometry[model.InstanceId].Transform;
            foreach (var street in block.Streets)
            {
                var points = StreetLayout.Sample(street).Points.Select(p => matrix.Transform(p.Position)).ToArray();
                double widthScale = Math.Max(matrix.Transform(new Vector3D(1, 0, 0)).Length, matrix.Transform(new Vector3D(0, 1, 0)).Length);
                if (!Touches(points, position, (street.Width / 2 + street.ShoulderWidth) * widthScale))
                {
                    continue;
                }
                if (block.Streets.Count != 1 || block.Connections.Count != 0 || street.Curved || street.Centerline.Points.Count != 2 || model.ParentInstanceId != Guid.Empty || Math.Abs(widthScale - 1) > .000001 || street.TrafficDirection != "Two-way")
                {
                    throw new ArgumentException("Automatic junction insertion requires an individual, unscaled, straight two-way street. Unsupported streets are left unchanged instead of being overlaid.");
                }
                var a = matrix.Transform(street.Centerline.Points[0].Position);
                var b = matrix.Transform(street.Centerline.Points[^1].Position);
                if (Math.Abs(a.Z - b.Z) > .01)
                {
                    throw new ArgumentException("Automatic junction insertion requires a level street.");
                }
                var direction = b - a;
                double length = direction.Length;
                direction.Normalize();
                double distance = Vector3D.DotProduct(new Point3D(position.X, position.Y, a.Z) - a, direction);
                if (distance >= 0 && distance <= length)
                {
                    hits.Add(new CommunityStreetHit(model.InstanceId, a, b, a + direction * distance, direction, distance, length));
                }
            }
        }
        if (hits.Count > 1)
        {
            throw new ArgumentException("More than one street lies under this junction. Choose an unambiguous straight street segment.");
        }
        return hits.SingleOrDefault();
    }
    private static bool Touches(IReadOnlyList<Point3D> points, Point3D position, double distance)
    {
        for (int i = 1; i < points.Count; i++)
        {
            var a = new Point3D(points[i - 1].X, points[i - 1].Y, 0);
            var b = new Point3D(points[i].X, points[i].Y, 0);
            var delta = b - a;
            if (delta.LengthSquared < .000001)
            {
                continue;
            }
            double t = Math.Clamp(Vector3D.DotProduct(new Point3D(position.X, position.Y, 0) - a, delta) / delta.LengthSquared, 0, 1);
            if ((new Point3D(position.X, position.Y, 0) - (a + delta * t)).Length <= distance)
            {
                return true;
            }
        }
        return false;
    }
}
