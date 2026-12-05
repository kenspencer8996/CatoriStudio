using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
/// <summary>Geometry tessellation and offsets. Movement uses the existing WorldPathMetrics and WorldPathPlayback.</summary>
public static class StreetLayout
{
    public static WorldPathDefinition Sample(StreetDefinition street)
    {
        var result = new WorldPathDefinition { Name = street.Name + " centerline" };
        var points = street.Centerline.Points.Select(p => p.Position).ToArray();
        for (int i = 0; i < points.Length - 1; i++)
        {
            var p0 = points[Math.Max(0, i - 1)];
            var p1 = points[i];
            var p2 = points[i + 1];
            var p3 = points[Math.Min(points.Length - 1, i + 2)];
            int steps = Math.Clamp((int)Math.Ceiling((p2 - p1).Length / 4), 1, 1000);
            for (int step = 0; step < steps; step++)
            {
                double t = (double)step / steps;
                Point3D p;
                if (street.Curved)
                {
                    p = new Point3D(
                        Cubic(p0.X, p1.X, p2.X, p3.X, t),
                        Cubic(p0.Y, p1.Y, p2.Y, p3.Y, t),
                        Cubic(p0.Z, p1.Z, p2.Z, p3.Z, t));
                }
                else
                {
                    p = p1 + (p2 - p1) * t;
                }
                result.Points.Add(Point(p));
            }
        }
        if (points.Length > 0)
        {
            result.Points.Add(Point(points[^1]));
        }
        return result;
    }
    private static double Cubic(double a, double b, double c, double d, double t)
    {
        return .5 * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t * t * t);
    }
    public static WorldPathPoint Point(Point3D p)
    {
        return new() { X = p.X, Y = p.Y, Z = p.Z };
    }
    public static Vector3D Tangent(WorldPathDefinition path, int index)
    {
        var d = path.Points[Math.Min(path.Points.Count - 1, index + 1)].Position - path.Points[Math.Max(0, index - 1)].Position;
        d.Z = 0;
        if (d.Length < .00001)
        {
            throw new ArgumentException("Street points must have distinct floor coordinates.");
        }
        d.Normalize();
        return d;
    }
    public static Point3D Offset(WorldPathDefinition path, int index, double offset, double elevation = 0)
    {
        var t = Tangent(path, index);
        return path.Points[index].Position + new Vector3D(-t.Y * offset, t.X * offset, elevation);
    }
    public static WorldPathDefinition OffsetPath(WorldPathDefinition center, double offset, double elevation = 0, bool reverse = false)
    {
        var result = new WorldPathDefinition();
        for (int i = 0; i < center.Points.Count; i++)
        {
            result.Points.Add(Point(Offset(center, i, offset, elevation)));
        }
        if (reverse)
        {
            result.Points = new(result.Points.Reverse());
        }
        return result;
    }
    public static WorldPathDefinition Approach(StreetDefinition street, WorldPathDefinition center)
    {
        if (!street.CulDeSac)
        {
            return center;
        }
        double walkRadius = street.BulbRadius + street.SidewalkWidth / 2;
        double offset = Math.Min(walkRadius * .95, SidewalkInner(street) + street.SidewalkWidth / 2);
        double cut = Math.Sqrt(walkRadius * walkRadius - offset * offset);
        double length = WorldPathMetrics.Length(center);
        double end = Math.Max(.1, length - cut);
        var result = new WorldPathDefinition();
        for (double distance = 0; distance < end; distance += 4)
        {
            result.Points.Add(Point(WorldPathMetrics.PositionAtPercent(center, distance / length * 100)));
        }
        result.Points.Add(Point(WorldPathMetrics.PositionAtPercent(center, end / length * 100)));
        return result;
    }
    public static bool HasSide(StreetDefinition street, int side)
    {
        return street.SidewalkSides == "Both" || street.SidewalkSides == (side > 0 ? "Left" : "Right");
    }
    public static double SidewalkInner(StreetDefinition street)
    {
        return street.Width / 2 + street.ShoulderWidth + street.GreenSpaceWidth + street.SidewalkDistance;
    }
    public static StreetLayoutInformation Information(StreetBlockDefinition block, Transform3D? transform = null)
    {
        transform ??= Transform3D.Identity;
        var result = new StreetLayoutInformation();
        foreach (var street in block.Streets)
        {
            var center = Sample(street);
            double length = WorldPathMetrics.Length(center);
            foreach (int side in new[] { 1, -1 })
            {
                string key = street.Id + ":" + (side > 0 ? "Left" : "Right");
                result.Boundaries[key + ":Road"] = Enumerable.Range(0, center.Points.Count).Select(i => transform.Transform(Offset(center, i, side * (street.Width / 2 + street.ShoulderWidth)))).ToList();
                double outer = SidewalkInner(street) + (HasSide(street, side) ? street.SidewalkWidth : 0);
                result.Boundaries[key + ":SidewalkInner"] = Enumerable.Range(0, center.Points.Count).Select(i => transform.Transform(Offset(center, i, side * SidewalkInner(street), street.SidewalkElevation))).ToList();
                result.Boundaries[key + ":SidewalkOuter"] = Enumerable.Range(0, center.Points.Count).Select(i => transform.Transform(Offset(center, i, side * outer, street.SidewalkElevation))).ToList();
                for (double distance = street.FrontageSpacing / 2; distance < length; distance += street.FrontageSpacing)
                {
                    int index = Math.Clamp((int)(distance / length * (center.Points.Count - 1)), 0, center.Points.Count - 1);
                    var tangent = Tangent(center, index);
                    var site = transform.Transform(Offset(center, index, side * (outer + street.LotDepth / 2)));
                    var drive = transform.Transform(Offset(center, index, side * (street.Width / 2)));
                    var walk = transform.Transform(Offset(center, index, side * (SidewalkInner(street) + street.SidewalkWidth / 2), street.SidewalkElevation));
                    var facing = transform.Transform(new Vector3D(side * tangent.Y, -side * tangent.X, 0));
                    result.Frontage.Add(new() { StreetId = street.Id, Side = side > 0 ? "Left" : "Right", X = site.X, Y = site.Y, Z = site.Z, FacingDegrees = Math.Atan2(facing.Y, facing.X) * 180 / Math.PI, AvailableFrontage = street.FrontageSpacing * transform.Transform(tangent).Length, LotDepth = street.LotDepth * facing.Length, DrivewayX = drive.X, DrivewayY = drive.Y, DrivewayZ = drive.Z, PedestrianX = walk.X, PedestrianY = walk.Y, PedestrianZ = walk.Z });
                    var anchor = transform.Transform(Offset(center, index, side * (street.Width / 2 + street.ShoulderWidth + street.GreenSpaceWidth / 2)));
                    result.Accessories.Add(new() { StreetId = street.Id, Side = side > 0 ? "Left" : "Right", X = anchor.X, Y = anchor.Y, Z = anchor.Z, RotationZ = Math.Atan2(facing.Y, facing.X) * 180 / Math.PI });
                }
            }
        }
        return result;
    }
}
