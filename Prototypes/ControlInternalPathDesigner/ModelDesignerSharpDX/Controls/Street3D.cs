using System.Numerics;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Geometry;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using SharpDX;
using SharpDX.Direct3D11;
using Vector3 = System.Numerics.Vector3;
namespace ModelDesignerSharpDX.Controls;
/// <summary>Native Z-up street/block geometry in feet. Markings are offset above pavement to avoid z-fighting.</summary>
public sealed class Street3D : GroupModel3D
{
    private Rect3D bounds = Rect3D.Empty;
    public Rect3D LocalBounds => bounds;
    public StreetBlockDefinition Definition
    {
        get;
    }
    public Street3D(StreetBlockDefinition definition)
    {
        StreetValidation.Validate(definition);
        Definition = StreetDocument.Clone(definition);
        Name = "StreetBlock_" + definition.Id.ToString("N");
        try
        {
            foreach (var street in Definition.Streets)
            {
                Build(street);
            }
            BuildJunctions();
            var routes = StreetPathGeneration.Generate(Definition, Definition.Id, Transform3D.Identity);
            foreach (var route in routes.Where(p => p.StreetPathKey.Contains(":turn:")))
            {
                var connection = Definition.Connections.Single(c => route.StreetPathKey.StartsWith(c.Id + ":", StringComparison.Ordinal));
                var from = Definition.Streets.Single(street => street.Id == connection.FromStreetId);
                var to = Definition.Streets.Single(street => street.Id == connection.ToStreetId);
                double halfWidth = Math.Max(from.LaneWidth, to.LaneWidth) / 2 + Math.Max(from.ShoulderWidth, to.ShoulderWidth);
                Strip(route, -halfWidth, halfWidth, -.072, from.SurfaceColor, "TurnSurface_" + route.PathId.ToString("N"), from.SurfaceMaterial);
            }
            foreach (var route in routes.Where(p => p.StreetPathKey.Contains(":sidewalk:")))
            {
                Strip(route, -2.5, 2.5, -.068, "#BFC1BE", "PedestrianConnection_" + route.PathId.ToString("N"));
            }
            foreach (var link in Definition.Connections.Where(c => c.Kind is not "Intersection" and not "T-intersection"))
            {
                bool pedestrian = link.Kind is "Sidewalk" or "Building entrance";
                Strip(link.Link, - (pedestrian ? 2.5 : 6), pedestrian ? 2.5 : 6, .01, pedestrian ? "#BFC1BE" : "#45484B", "Connection_" + link.Id);
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }
    private void AddMesh(MeshBuilder mesh, string color, string name, string material = "")
    {
        var geometry = mesh.ToMeshGeometry3D();
        if (geometry.Positions is null || geometry.Positions.Count == 0)
        {
            return;
        }
        var c = (System.Windows.Media.Color)ColorConverter.ConvertFromString(color);
        foreach (var p in geometry.Positions)
        {
            bounds.Union(new Point3D(p.X, p.Y, p.Z));
        }
        Children.Add(new MeshGeometryModel3D
        {
            Name = name.Replace('-', '_'),
            Geometry = geometry,
            Material = new PhongMaterial { DiffuseColor = new Color4(c.R / 255f, c.G / 255f, c.B / 255f, 1), SpecularShininess = material == "Concrete" ? 4 : 1, SpecularColor = new Color4(.02f, .02f, .02f, 1) },
            CullMode = CullMode.None
        });
    }
    private static Vector3 V(Point3D p)
    {
        return new((float)p.X, (float)p.Y, (float)p.Z);
    }
    private void Strip(WorldPathDefinition center, double left, double right, double height, string color, string name, string material = "")
    {
        if (left > right)
        {
            (left, right) = (right, left);
        }
        var mesh = new MeshBuilder();
        for (int i = 1; i < center.Points.Count; i++)
        {
            mesh.AddQuad(V(StreetLayout.Offset(center, i - 1, left, height)), V(StreetLayout.Offset(center, i, left, height)), V(StreetLayout.Offset(center, i, right, height)), V(StreetLayout.Offset(center, i - 1, right, height)));
        }
        AddMesh(mesh, color, name, material);
    }
    private void Dashed(WorldPathDefinition center, double offset, StreetDefinition s, string color, string name, bool dashed)
    {
        if (!dashed)
        {
            Strip(center, offset - s.LineWidth / 2, offset + s.LineWidth / 2, .035, color, name);
            return;
        }
        var shifted = StreetLayout.OffsetPath(center, offset);
        double shiftedLength = WorldPathMetrics.Length(shifted);
        var mesh = new MeshBuilder();
        for (double start = 0; start < shiftedLength; start += s.DashLength + s.DashSpacing)
        {
            double end = Math.Min(shiftedLength, start + s.DashLength);
            var dash = new WorldPathDefinition();
            int steps = Math.Max(1, (int)Math.Ceiling((end - start) / 2));
            for (int i = 0; i <= steps; i++)
            {
                dash.Points.Add(StreetLayout.Point(WorldPathMetrics.PositionAtPercent(shifted, (start + (end - start) * i / steps) / shiftedLength * 100)));
            }
            for (int i = 1; i < dash.Points.Count; i++)
            {
                mesh.AddQuad(V(StreetLayout.Offset(dash, i - 1, -s.LineWidth / 2, .035)), V(StreetLayout.Offset(dash, i, -s.LineWidth / 2, .035)), V(StreetLayout.Offset(dash, i, s.LineWidth / 2, .035)), V(StreetLayout.Offset(dash, i - 1, s.LineWidth / 2, .035)));
            }
        }
        AddMesh(mesh, color, name);
    }
    private void Build(StreetDefinition s)
    {
        var path = StreetLayout.Sample(s);
        Strip(path, -s.Width / 2 - s.ShoulderWidth, s.Width / 2 + s.ShoulderWidth, 0, s.SurfaceColor, "Road_" + s.Id, s.SurfaceMaterial);
        var fullPath = path;
        path = StreetLayout.Approach(s, path);
        foreach (int side in new[] { 1, -1 })
        {
            double inner = s.Width / 2 + s.ShoulderWidth;
            if (s.GreenSpaceWidth > 0)
            {
                Strip(path, side * inner, side * (inner + s.GreenSpaceWidth), .015, "#5B874D", "Green_" + side + "_" + s.Id);
            }
            if (StreetLayout.HasSide(s, side))
            {
                double sidewalk = StreetLayout.SidewalkInner(s);
                Strip(path, side * sidewalk, side * (sidewalk + s.SidewalkWidth), s.SidewalkElevation, s.SidewalkColor, "Sidewalk_" + side + "_" + s.Id, s.SidewalkMaterial);
                if (s.Curbs)
                {
                    var mesh = new MeshBuilder();
                    for (int i = 1; i < path.Points.Count; i++)
                    {
                        var a = StreetLayout.Offset(path, i - 1, side * inner);
                        var b = StreetLayout.Offset(path, i, side * inner);
                        mesh.AddQuad(V(a), V(b), V(b + new Vector3D(0, 0, s.CurbHeight)), V(a + new Vector3D(0, 0, s.CurbHeight)));
                    }
                    AddMesh(mesh, s.SidewalkColor, "Curb_" + side + "_" + s.Id);
                    Strip(path, side * inner, side * (inner + .5), s.CurbHeight, s.SidewalkColor, "CurbTop_" + side + "_" + s.Id);
                }
            }
        }
        if (s.CenterlineStyle != "None")
        {
            if (s.CenterlineStyle == "Double")
            {
                Dashed(path, -.4, s, s.CenterlineColor, "CenterLeft_" + s.Id, false);
                Dashed(path, .4, s, s.CenterlineColor, "CenterRight_" + s.Id, false);
            }
            else
            {
                Dashed(path, 0, s, s.CenterlineColor, "Center_" + s.Id, s.CenterlineStyle == "Dashed");
            }
        }
        if (s.LaneDividers)
        {
            for (int lane = 1; lane < s.Lanes; lane++)
            {
                double offset = (lane - s.Lanes / 2d) * s.LaneWidth;
                if (Math.Abs(offset) > .01 || s.TrafficDirection != "Two-way")
                {
                    Dashed(path, offset, s, s.DividerColor, "Divider_" + lane + "_" + s.Id, true);
                }
            }
        }
        if (s.EdgeLines)
        {
            Dashed(path, -s.Width / 2 + .3, s, s.DividerColor, "EdgeRight_" + s.Id, false);
            Dashed(path, s.Width / 2 - .3, s, s.DividerColor, "EdgeLeft_" + s.Id, false);
        }
        var markings = new MeshBuilder();
        foreach (int end in new[] { 0, path.Points.Count - 1 })
        {
            var p = path.Points[end].Position;
            var t = StreetLayout.Tangent(path, end) * (end == 0 ? 1 : -1);
            if (s.StopLines)
            {
                Rectangle(markings, p + t * 7, t, -s.Width / 2, s.Width / 2, 0, 1, .04);
            }
            if (s.Crosswalks)
            {
                for (double offset = -s.Width / 2; offset < s.Width / 2; offset += 3)
                {
                    Rectangle(markings, p + t * 2, t, offset, Math.Min(offset + 1.5, s.Width / 2), 0, 4, .045);
                }
            }
        }
        double length = WorldPathMetrics.Length(path);
        for (int lane = 0; lane < s.Lanes; lane++)
        {
            if (s.Arrows)
            {
                int index = path.Points.Count / 2;
                double offset = (lane + .5 - s.Lanes / 2d) * s.LaneWidth;
                var p = StreetLayout.Offset(path, index, offset);
                var t = StreetLayout.Tangent(path, index) * (StreetPathGeneration.IsReverse(s, lane) ? -1 : 1);
                var n = new Vector3D(-t.Y, t.X, 0);
                Rectangle(markings, p, t, -.3, .3, -5, 1, .04);
                markings.AddTriangle(V(p + t * 5 + new Vector3D(0, 0, .04)), V(p + n * 2 + new Vector3D(0, 0, .04)), V(p - n * 2 + new Vector3D(0, 0, .04)));
            }
        }
        if (s.ParkingMarkings)
        {
            for (double distance = 10; distance < length - 10; distance += 20)
            {
                int index = Math.Clamp((int)(distance / length * (path.Points.Count - 1)), 0, path.Points.Count - 1);
                foreach (int side in new[] { 1, -1 })
                {
                    Rectangle(markings, path.Points[index].Position, StreetLayout.Tangent(path, index), side * (s.Width / 2 - 7), side * (s.Width / 2), 0, s.LineWidth, .04);
                }
            }
        }
        AddMesh(markings, s.DividerColor, "TransverseMarkings_" + s.Id);
        if (s.CulDeSac)
        {
            var p = fullPath.Points[^1].Position;
            var direction = StreetLayout.Tangent(fullPath, fullPath.Points.Count - 1);
            double heading = Math.Atan2(direction.Y, direction.X);
            double opening = Math.Asin(Math.Min(.95, (StreetLayout.SidewalkInner(s) + s.SidewalkWidth / 2) / (s.BulbRadius + s.SidewalkWidth / 2)));
            var disk = new MeshBuilder();
            var ring = new MeshBuilder();
            for (int i = 0; i < 96; i++)
            {
                double a = i * Math.PI * 2 / 96;
                double b = (i + 1) * Math.PI * 2 / 96;
                Point3D Circle(double angle, double radius, double z)
                {
                    return p + new Vector3D(Math.Cos(angle) * radius, Math.Sin(angle) * radius, z);
                }
                disk.AddTriangle(V(p + new Vector3D(0, 0, .01)), V(Circle(a, s.BulbRadius, .01)), V(Circle(b, s.BulbRadius, .01)));
                double relative = Math.Atan2(Math.Sin((a + b) / 2 - heading - Math.PI), Math.Cos((a + b) / 2 - heading - Math.PI));
                if (s.SidewalkSides != "Neither" && Math.Abs(relative) > opening)
                {
                    ring.AddQuad(V(Circle(a, s.BulbRadius, s.SidewalkElevation)), V(Circle(a, s.BulbRadius + s.SidewalkWidth, s.SidewalkElevation)), V(Circle(b, s.BulbRadius + s.SidewalkWidth, s.SidewalkElevation)), V(Circle(b, s.BulbRadius, s.SidewalkElevation)));
                }
            }
            AddMesh(disk, s.SurfaceColor, "Bulb_" + s.Id);
            AddMesh(ring, s.SidewalkColor, "BulbSidewalk_" + s.Id);
        }
    }
    private static void Rectangle(MeshBuilder mesh, Point3D p, Vector3D tangent, double left, double right, double start, double end, double z)
    {
        if (left > right)
        {
            (left, right) = (right, left);
        }
        var n = new Vector3D(-tangent.Y, tangent.X, 0);
        var up = new Vector3D(0, 0, z);
        mesh.AddQuad(V(p + n * left + tangent * start + up), V(p + n * left + tangent * end + up), V(p + n * right + tangent * end + up), V(p + n * right + tangent * start + up));
    }
    private void BuildJunctions()
    {
        var groups = new List<HashSet<(Guid Id, bool End)>>();
        foreach (var link in Definition.Connections.Where(c => c.Kind is "Intersection" or "T-intersection"))
        {
            var keys = new HashSet<(Guid, bool)> { (link.FromStreetId, link.FromEnd), (link.ToStreetId, link.ToEnd) };
            foreach (var group in groups.Where(g => g.Overlaps(keys)).ToArray())
            {
                keys.UnionWith(group);
                groups.Remove(group);
            }
            groups.Add(keys);
        }
        int number = 0;
        foreach (var group in groups)
        {
            var mouths = new List<Point3D>();
            foreach (var key in group)
            {
                var street = Definition.Streets.Single(s => s.Id == key.Id);
                var path = StreetLayout.Sample(street);
                int index = key.End ? path.Points.Count - 1 : 0;
                mouths.Add(StreetLayout.Offset(path, index, street.Width / 2 + street.ShoulderWidth, .008));
                mouths.Add(StreetLayout.Offset(path, index, -street.Width / 2 - street.ShoulderWidth, .008));
            }
            var points = mouths.Distinct().OrderBy(p => p.X).ThenBy(p => p.Y).ToList();
            var lower = new List<Point3D>();
            var upper = new List<Point3D>();
            foreach (var p in points)
            {
                while (lower.Count >= 2 && Cross(lower[^2], lower[^1], p) <= 0)
                {
                    lower.RemoveAt(lower.Count - 1);
                }
                lower.Add(p);
            }
            foreach (var p in points.AsEnumerable().Reverse())
            {
                while (upper.Count >= 2 && Cross(upper[^2], upper[^1], p) <= 0)
                {
                    upper.RemoveAt(upper.Count - 1);
                }
                upper.Add(p);
            }
            var hull = lower.Take(Math.Max(0, lower.Count - 1)).Concat(upper.Take(Math.Max(0, upper.Count - 1))).ToList();
            var mesh = new MeshBuilder();
            for (int i = 1; i < hull.Count - 1; i++)
            {
                mesh.AddTriangle(V(hull[0]), V(hull[i]), V(hull[i + 1]));
            }
            AddMesh(mesh, Definition.Streets.Single(s => s.Id == group.First().Id).SurfaceColor, "Intersection_" + number++);
        }
    }
    private static double Cross(Point3D a, Point3D b, Point3D c)
    {
        return (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
    }
}
