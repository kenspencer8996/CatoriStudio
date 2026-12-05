using System.Windows;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityPerimeterEntrances
{
    public static List<CommunityPerimeterNode> Find(IReadOnlyList<CommunityEndpoint> ends, IReadOnlyList<CommunityOccupiedArea> occupied, Rect border, double z)
    {
        var result = new List<CommunityPerimeterNode>();
        var defaults = CommunityEndpointGeometry.Read(StreetPresets.Create("Straight street"), Guid.NewGuid(), Transform3D.Identity)[0];
        foreach (var end in ends)
        {
            if (Math.Abs(end.Position.Z - z) > .05 || !CommunityEndpointGeometry.Compatible(end, defaults))
            {
                continue;
            }
            int direction = Direction(end.Outward);
            if ((end.Outward - Vector(direction)).Length > .000001)
            {
                continue;
            }
            var point = direction switch
            {
                0 => new Point3D(border.Right, end.Position.Y, z),
                1 => new Point3D(end.Position.X, border.Bottom, z),
                2 => new Point3D(border.Left, end.Position.Y, z),
                _ => new Point3D(end.Position.X, border.Top, z)
            };
            double halfWidth = end.SidewalkSetback + end.SidewalkWidth;
            var corridor = new Rect(new Point(end.Position.X, end.Position.Y), new Point(point.X, point.Y));
            corridor = direction % 2 == 0 ? new Rect(corridor.X, corridor.Y - halfWidth, corridor.Width, 2 * halfWidth) : new Rect(corridor.X - halfWidth, corridor.Y, 2 * halfWidth, corridor.Height);
            if (occupied.Any(a => a.InstanceId != end.InstanceId && CommunityLotGenerator.Overlaps(corridor, a.Bounds)))
            {
                continue;
            }
            var arms = direction % 2 == 0 ? new[] { 1, 3, (direction + 2) % 4 } : new[] { 0, 2, (direction + 2) % 4 };
            result.Add(new CommunityPerimeterNode(point, arms, end));
        }
        return result.GroupBy(n => (Math.Round(n.Position.X, 3), Math.Round(n.Position.Y, 3))).Select(g => g.OrderBy(n => (n.Position - n.Entrance!.Position).Length).First()).ToList();
    }
    public static int Direction(Vector3D vector)
    {
        return Math.Abs(vector.X) > Math.Abs(vector.Y) ? vector.X > 0 ? 0 : 2 : vector.Y > 0 ? 1 : 3;
    }
    public static Vector3D Vector(int direction)
    {
        return direction switch { 0 => new Vector3D(1, 0, 0), 1 => new Vector3D(0, 1, 0), 2 => new Vector3D(-1, 0, 0), _ => new Vector3D(0, -1, 0) };
    }
}
