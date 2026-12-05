using System.Windows.Media;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class StreetValidation
{
    public static void Validate(StreetBlockDefinition block)
    {
        if (block.SchemaVersion != 2 || block.Id == Guid.Empty || string.IsNullOrWhiteSpace(block.Name) || block.Streets is null || block.Connections is null || block.Streets.Count is < 1 or > 100)
        {
            throw new ArgumentException("A version 2 street block requires an ID, name and 1–100 streets.");
        }
        if (block.Streets.Any(s => s is null || s.Id == Guid.Empty) || block.Streets.Select(s => s.Id).Distinct().Count() != block.Streets.Count)
        {
            throw new ArgumentException("Street IDs must be nonempty and unique.");
        }
        var sampled = new Dictionary<Guid, WorldPathDefinition>();
        foreach (var s in block.Streets)
        {
            if (string.IsNullOrWhiteSpace(s.Name) || string.IsNullOrWhiteSpace(s.StreetType) || s.Centerline is null || s.Centerline.Points is null || s.Centerline.Points.Count is < 2 or > 1000)
            {
                throw new ArgumentException("Every street requires a name, type and 2–1000 centerline points.");
            }
            Positive(s.Width, 2, 300, "Road width");
            Positive(s.LaneWidth, 2, 30, "Lane width");
            if (s.Lanes is < 1 or > 12 || s.LaneWidth * s.Lanes > s.Width + .001 || s.TrafficDirection == "Two-way" && (s.Lanes < 2 || s.Lanes % 2 != 0))
            {
                throw new ArgumentException(s.Name + ": lanes must fit the road width; two-way roads need an even number of lanes (at least two).");
            }
            if (!new[] { "One-way forward", "One-way reverse", "Two-way" }.Contains(s.TrafficDirection) || !new[] { "Neither", "Left", "Right", "Both" }.Contains(s.SidewalkSides) || !new[] { "None", "Solid", "Dashed", "Double" }.Contains(s.CenterlineStyle))
            {
                throw new ArgumentException("Choose a supported traffic direction, sidewalk side and centerline style.");
            }
            foreach (double value in new[] { s.ShoulderWidth, s.GreenSpaceWidth, s.SidewalkDistance, s.SidewalkElevation, s.CurbHeight })
            {
                Positive(value, 0, 100, "Shoulder, green space, sidewalk and curb dimensions");
            }
            Positive(s.SidewalkWidth, 1, 30, "Sidewalk width");
            Positive(s.LineWidth, .05, 3, "Marking width");
            Positive(s.DashLength, .1, 100, "Dash length");
            Positive(s.DashSpacing, .1, 200, "Dash spacing");
            Positive(s.FrontageSpacing, 10, 1000, "Frontage spacing");
            Positive(s.LotDepth, 5, 2000, "Lot depth");
            Positive(s.BulbRadius, s.CulDeSac ? s.Width / 2 + s.ShoulderWidth : 1, 150, "Cul-de-sac radius");
            Positive(s.Elevation, -10000, 10000, "Street elevation");
            foreach (string color in new[] { s.SurfaceColor, s.CenterlineColor, s.DividerColor, s.SidewalkColor })
            {
                try
                {
                    _ = ColorConverter.ConvertFromString(color);
                }
                catch (Exception e) when (e is FormatException or NotSupportedException or ArgumentException)
                {
                    throw new ArgumentException("Invalid street color: " + color);
                }
            }
            if (s.Centerline.Points.Any(point => point is null))
            {
                throw new ArgumentException("Street centerline points cannot be null.");
            }
            for (int i = 1; i < s.Centerline.Points.Count; i++)
            {
                var delta = s.Centerline.Points[i].Position - s.Centerline.Points[i - 1].Position;
                if (!double.IsFinite(delta.Length) || Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y) < .1)
                {
                    throw new ArgumentException(s.Name + ": consecutive points must be at least 0.1 ft apart on the floor.");
                }
            }
            var path = StreetLayout.Sample(s);
            Positive(WorldPathMetrics.Length(path), 1, 100000, "Street length");
            if (s.CulDeSac && StreetLayout.SidewalkInner(s) + s.SidewalkWidth / 2 >= (s.BulbRadius + s.SidewalkWidth / 2) * .95)
            {
                throw new ArgumentException("Increase the cul-de-sac radius or reduce the green space / sidewalk setback so the approach fits the bulb.");
            }
            if (s.CulDeSac && WorldPathMetrics.Length(path) < s.BulbRadius * 2)
            {
                throw new ArgumentException("A cul-de-sac approach must be at least twice its bulb radius in length.");
            }
            if (path.Points.Count > 25000)
            {
                throw new ArgumentException("Reduce street length or point count; the preview supports 25,000 samples per street.");
            }
            sampled[s.Id] = path;
            // Check the authored polygon for self-crossing without treating adjacent segments as intersections.
            CheckCrossings(s.Centerline, s.Centerline, true, s.Name + ": centerline intersects itself.");
        }
        if (block.Connections.Any(c => c is null || c.Id == Guid.Empty) || block.Connections.Select(c => c.Id).Distinct().Count() != block.Connections.Count)
        {
            throw new ArgumentException("Connection IDs must be nonempty and unique.");
        }
        foreach (var c in block.Connections)
        {
            if (c.Link is null || c.Link.Points is null || c.Link.Points.Any(point => point is null))
            {
                throw new ArgumentException("Connections require a valid editable link path.");
            }
            if (!sampled.ContainsKey(c.FromStreetId) || c.FromStreetId == c.ToStreetId || !sampled.ContainsKey(c.ToStreetId) && (c.ToStreetId != Guid.Empty || c.Kind is "Intersection" or "T-intersection"))
            {
                throw new ArgumentException("Connections must reference two different streets in this block.");
            }
            if (!new[] { "Intersection", "T-intersection", "Driveway", "Parking lot", "Building entrance", "Sidewalk" }.Contains(c.Kind))
            {
                throw new ArgumentException("Choose a supported street connection type.");
            }
            var a = sampled[c.FromStreetId].Points[c.FromEnd ? sampled[c.FromStreetId].Points.Count - 1 : 0].Position;
            var b = sampled.TryGetValue(c.ToStreetId, out var target) ? target.Points[c.ToEnd ? target.Points.Count - 1 : 0].Position : c.Link.Points.LastOrDefault()?.Position ?? a;
            if (c.Kind is "Intersection" or "T-intersection")
            {
                if ((a - b).Length > 150 || Math.Abs(a.Z - b.Z) > 1)
                {
                    throw new ArgumentException("Intersection mouths must be within 150 ft and at matching elevations (within 1 ft).");
                }
            }
            else if (c.Link is null || c.Link.Points.Count < 2 || WorldPathMetrics.Length(c.Link) < .1 || (c.Link.Points[0].Position - a).Length > 150 || (c.Link.Points[^1].Position - b).Length > 150)
            {
                throw new ArgumentException("Driveway, entrance, parking and sidewalk links require at least two points near the connected street ends.");
            }
        }
        for (int i = 0; i < block.Streets.Count; i++)
        {
            for (int j = i + 1; j < block.Streets.Count; j++)
            {
                var a = block.Streets[i];
                var b = block.Streets[j];
                var links = block.Connections.Where(c => c.FromStreetId == a.Id && c.ToStreetId == b.Id || c.FromStreetId == b.Id && c.ToStreetId == a.Id).ToArray();
                var ap = sampled[a.Id];
                var bp = sampled[b.Id];
                double clearance = a.Width / 2 + a.ShoulderWidth + b.Width / 2 + b.ShoulderWidth;
                // Sample at four-foot intervals, with endpoint inclusion; reject overlapping road corridors away from an explicit junction.
                for (int ai = 0; ai < ap.Points.Count; ai += Math.Max(1, ap.Points.Count / 500))
                {
                    var p = ap.Points[ai].Position;
                    for (int bi = 1; bi < bp.Points.Count; bi++)
                    {
                        var q = bp.Points[bi - 1].Position;
                        var end = bp.Points[bi].Position;
                        if (Math.Abs(p.Z - (q.Z + end.Z) / 2) > 2 || Distance(p, q, end) >= clearance - .05)
                        {
                            continue;
                        }
                        bool junction = links.Any(link =>
                        {
                            bool aEnd = link.FromStreetId == a.Id ? link.FromEnd : link.ToEnd;
                            bool bEnd = link.FromStreetId == b.Id ? link.FromEnd : link.ToEnd;
                            var ae = ap.Points[aEnd ? ap.Points.Count - 1 : 0].Position;
                            var be = bp.Points[bEnd ? bp.Points.Count - 1 : 0].Position;
                            return (p - ae).Length <= clearance * 2 + (ae - be).Length && (q - be).Length <= clearance * 2 + (ae - be).Length;
                        });
                        if (!junction)
                        {
                            throw new ArgumentException("Street road surfaces overlap away from a connection: " + a.Name + " / " + b.Name + ". Connect the ends or separate the streets.");
                        }
                    }
                }
            }
        }
    }
    private static void Positive(double v, double min, double max, string label)
    {
        if (!double.IsFinite(v) || v < min || v > max)
        {
            throw new ArgumentException(label + " must be between " + min + " and " + max + " feet.");
        }
    }
    private static void CheckCrossings(WorldPathDefinition a, WorldPathDefinition b, bool same, string message)
    {
        for (int i = 1; i < a.Points.Count; i++)
        {
            for (int j = same ? i + 2 : 1; j < b.Points.Count; j++)
            {
                var p = a.Points[i - 1].Position;
                var q = a.Points[i].Position;
                var r = b.Points[j - 1].Position;
                var s = b.Points[j].Position;
                if (Cross(q - p, r - p) * Cross(q - p, s - p) < -.0001 && Cross(s - r, p - r) * Cross(s - r, q - r) < -.0001)
                {
                    throw new ArgumentException(message);
                }
            }
        }
    }
    private static double Distance(Point3D p, Point3D a, Point3D b)
    {
        var d = b - a;
        double denominator = d.X * d.X + d.Y * d.Y;
        double t = denominator == 0 ? 0 : Math.Clamp(((p.X - a.X) * d.X + (p.Y - a.Y) * d.Y) / denominator, 0, 1);
        return Math.Sqrt(Math.Pow(p.X - a.X - t * d.X, 2) + Math.Pow(p.Y - a.Y - t * d.Y, 2));
    }
    private static double Cross(Vector3D a, Vector3D b)
    {
        return a.X * b.Y - a.Y * b.X;
    }
}
