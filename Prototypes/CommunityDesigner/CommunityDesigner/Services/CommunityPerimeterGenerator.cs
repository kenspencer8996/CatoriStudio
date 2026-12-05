using System.Windows;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityPerimeterGenerator
{
    private const double Reach = 90;
    public static CommunityGenerationPlan Generate(IReadOnlyList<CommunityEndpoint> freeEnds, IReadOnlyList<CommunityOccupiedArea> occupied)
    {
        if (occupied.Count == 0)
        {
            throw new ArgumentException("Add a community before creating outside streets.");
        }
        double z = freeEnds.FirstOrDefault()?.Position.Z ?? 0;
        if (freeEnds.Any(e => Math.Abs(e.Position.Z - z) > .05))
        {
            throw new ArgumentException("Outside streets require street endpoints on the same level.");
        }
        var border = Rect.Empty;
        foreach (var area in occupied)
        {
            border.Union(area.Bounds);
        }
        double margin = WorldPathMetrics.Length(StreetPresets.Create("Straight street").Streets.Single().Centerline);
        border.Inflate(margin, margin);
        var corners = new[]
        {
            new CommunityPerimeterNode(new Point3D(border.Left, border.Top, z), new[] { 0, 1 }),
            new CommunityPerimeterNode(new Point3D(border.Right, border.Top, z), new[] { 1, 2 }),
            new CommunityPerimeterNode(new Point3D(border.Right, border.Bottom, z), new[] { 2, 3 }),
            new CommunityPerimeterNode(new Point3D(border.Left, border.Bottom, z), new[] { 3, 0 })
        };
        var entrances = CommunityPerimeterEntrances.Find(freeEnds, occupied, border, z);
        var plan = new CommunityGenerationPlan(new CommunityGenerationOptions("Outside streets", 0, 0, 0));
        foreach (var node in corners.Concat(entrances))
        {
            Junction(plan, node);
        }
        for (int side = 0; side < 4; side++)
        {
            int outward = (side + 3) % 4;
            var direction = CommunityPerimeterEntrances.Vector(side);
            var nodes = new[] { corners[side] }.Concat(entrances.Where(n => CommunityPerimeterEntrances.Direction(n.Entrance!.Outward) == outward)).Append(corners[(side + 1) % 4]).OrderBy(n => n.Position.X * direction.X + n.Position.Y * direction.Y).ToArray();
            for (int index = 0; index < nodes.Length - 1; index++)
            {
                if ((nodes[index + 1].Position - nodes[index].Position).Length < 2 * Reach + 10)
                {
                    throw new ArgumentException("Street ends are too close for outside junctions. Separate them by at least 190 feet, then try again.");
                }
                CommunityStreetPieces.Straight(plan, $"Outside street {side + 1} / segment {index + 1}", nodes[index].Position + direction * Reach, nodes[index + 1].Position - direction * Reach, "Outside");
            }
        }
        int connectionNumber = 0;
        foreach (var node in entrances)
        {
            connectionNumber++;
            CommunityStreetPieces.Straight(plan, "Outside connection " + connectionNumber, node.Entrance!.Position, node.Position - node.Entrance.Outward * Reach, "Outside");
        }
        CommunityConnectionGenerator.Generate(plan);
        return plan;
    }
    private static void Junction(CommunityGenerationPlan plan, CommunityPerimeterNode node)
    {
        var block = StreetPresets.Create("Intersection");
        block.Name = node.Entrance is null ? "Outside corner" : "Outside T-junction";
        block.LayoutRole = "Outside";
        for (int index = block.Streets.Count - 1; index >= 0; index--)
        {
            if (!node.Arms.Contains(index))
            {
                block.Streets.RemoveAt(index);
            }
        }
        var ids = block.Streets.Select(s => s.Id).ToHashSet();
        foreach (var connection in block.Connections.Where(c => !ids.Contains(c.FromStreetId) || !ids.Contains(c.ToStreetId)).ToArray())
        {
            block.Connections.Remove(connection);
        }
        foreach (var arm in block.Streets)
        {
            arm.Centerline.Points[0].X *= Reach / 300;
            arm.Centerline.Points[0].Y *= Reach / 300;
        }
        CommunityStreetPieces.Add(plan, block, node.Position.X, node.Position.Y, true, node.Position.Z);
        plan.Streets[^1].Instance.Name = block.Name + " " + plan.Streets.Count(s => s.Definition.Name == block.Name);
    }
}
