using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class StreetPathGeneration
{
    public static bool IsReverse(StreetDefinition s, int lane)
    {
        return s.TrafficDirection == "One-way reverse" || s.TrafficDirection == "Two-way" && lane >= (s.Lanes + 1) / 2;
    }
    public static List<WorldPathDefinition> Generate(StreetBlockDefinition block, Guid instanceId, Transform3D transform)
    {
        StreetValidation.Validate(block);
        var result = new List<WorldPathDefinition>();
        var lanes = new Dictionary<Guid, List<(WorldPathDefinition Path, bool Reverse)>>();
        foreach (var s in block.Streets)
        {
            var center = StreetLayout.Sample(s);
            lanes[s.Id] = new();
            for (int lane = 0; lane < s.Lanes; lane++)
            {
                bool reverse = IsReverse(s, lane);
                double offset = (lane + .5 - s.Lanes / 2d) * s.LaneWidth;
                var path = StreetLayout.OffsetPath(center, offset, .08, reverse);
                lanes[s.Id].Add((path, reverse));
                Add(path, s.Id + ":lane:" + lane, s.Name + " — lane " + (lane + 1) + (reverse ? " reverse" : " forward"), "DeepSkyBlue");
            }
            foreach (int side in new[] { 1, -1 })
            {
                if (StreetLayout.HasSide(s, side))
                {
                    var path = StreetLayout.OffsetPath(StreetLayout.Approach(s, center), side * (StreetLayout.SidewalkInner(s) + s.SidewalkWidth / 2), s.SidewalkElevation + .08);
                    Add(path, s.Id + ":walk:" + side, s.Name + (side > 0 ? " — left sidewalk" : " — right sidewalk"), "LimeGreen");
                }
            }
            if (s.Crosswalks && s.SidewalkSides == "Both")
            {
                foreach (int index in new[] { 0, center.Points.Count - 1 })
                {
                    var path = new WorldPathDefinition();
                    path.Points.Add(StreetLayout.Point(StreetLayout.Offset(center, index, StreetLayout.SidewalkInner(s) + s.SidewalkWidth / 2, s.SidewalkElevation + .08)));
                    path.Points.Add(StreetLayout.Point(StreetLayout.Offset(center, index, s.Width / 2, .08)));
                    path.Points.Add(StreetLayout.Point(StreetLayout.Offset(center, index, -s.Width / 2, .08)));
                    path.Points.Add(StreetLayout.Point(StreetLayout.Offset(center, index, -StreetLayout.SidewalkInner(s) - s.SidewalkWidth / 2, s.SidewalkElevation + .08)));
                    Add(path, s.Id + ":crosswalk:" + index, s.Name + " — crosswalk " + (index == 0 ? "start" : "end"), "LimeGreen");
                }
            }
            if (s.CulDeSac)
            {
                if (s.SidewalkSides == "Both")
                {
                    var approach = StreetLayout.Approach(s, center);
                    var t = StreetLayout.Tangent(center, center.Points.Count - 1);
                    double heading = Math.Atan2(t.Y, t.X);
                    double radius = s.BulbRadius + s.SidewalkWidth / 2;
                    double angle = Math.Asin(Math.Min(.95, (StreetLayout.SidewalkInner(s) + s.SidewalkWidth / 2) / radius));
                    var arc = new WorldPathDefinition();
                    var p = center.Points[^1].Position;
                    arc.Points.Add(StreetLayout.Point(StreetLayout.Offset(approach, approach.Points.Count - 1, StreetLayout.SidewalkInner(s) + s.SidewalkWidth / 2, s.SidewalkElevation + .08)));
                    for (int i = 1; i < 96; i++)
                    {
                        double a = heading + Math.PI - angle - (Math.PI * 2 - 2 * angle) * i / 96;
                        arc.Points.Add(StreetLayout.Point(p + new Vector3D(Math.Cos(a) * radius, Math.Sin(a) * radius, s.SidewalkElevation + .08)));
                    }
                    arc.Points.Add(StreetLayout.Point(StreetLayout.Offset(approach, approach.Points.Count - 1, -StreetLayout.SidewalkInner(s) - s.SidewalkWidth / 2, s.SidewalkElevation + .08)));
                    Add(arc, s.Id + ":bulb-sidewalk", s.Name + " — cul-de-sac sidewalk", "LimeGreen");
                }
                var incoming = lanes[s.Id].FirstOrDefault(l => !l.Reverse).Path;
                var outgoing = lanes[s.Id].FirstOrDefault(l => l.Reverse).Path;
                if (incoming is not null && outgoing is not null)
                {
                    var t = StreetLayout.Tangent(center, center.Points.Count - 1);
                    var turn = Curve(incoming.Points[^1].Position, outgoing.Points[0].Position, t, -t, s.BulbRadius * 1.15);
                    Add(turn, s.Id + ":bulb-turn", s.Name + " — cul-de-sac turn", "DeepSkyBlue");
                }
            }
        }
        foreach (var c in block.Connections)
        {
            if (c.Kind is "Intersection" or "T-intersection")
            {
                Turns(c.FromStreetId, c.FromEnd, c.ToStreetId, c.ToEnd, "a");
                Turns(c.ToStreetId, c.ToEnd, c.FromStreetId, c.FromEnd, "b");
                var a = block.Streets.Single(s => s.Id == c.FromStreetId);
                var b = block.Streets.Single(s => s.Id == c.ToStreetId);
                foreach (int side in new[] { 1, -1 })
                {
                    if (!StreetLayout.HasSide(a, side))
                    {
                        continue;
                    }
                    int targetSide = c.FromEnd == c.ToEnd ? -side : side;
                    if (!StreetLayout.HasSide(b, targetSide))
                    {
                        continue;
                    }
                    var ap = StreetLayout.Sample(a);
                    var bp = StreetLayout.Sample(b);
                    int ai = c.FromEnd ? ap.Points.Count - 1 : 0;
                    int bi = c.ToEnd ? bp.Points.Count - 1 : 0;
                    var start = StreetLayout.Offset(ap, ai, side * (StreetLayout.SidewalkInner(a) + a.SidewalkWidth / 2), a.SidewalkElevation + .08);
                    var end = StreetLayout.Offset(bp, bi, targetSide * (StreetLayout.SidewalkInner(b) + b.SidewalkWidth / 2), b.SidewalkElevation + .08);
                    if (Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2)) < .01)
                    {
                        // Collinear sidewalks already meet; avoid creating a zero-length crossing/ramp.
                        continue;
                    }
                    var path = Curve(start, end, StreetLayout.Tangent(ap, ai) * (c.FromEnd ? 1 : -1), StreetLayout.Tangent(bp, bi) * (c.ToEnd ? -1 : 1));
                    // Curb ramps meet the sidewalks, then the crossing stays on the junction surface.
                    for (int i = 0; i < path.Points.Count; i++)
                    {
                        double t = (double)i / (path.Points.Count - 1);
                        double ramp = i < 3 ? a.SidewalkElevation * (1 - i / 3d) : i > path.Points.Count - 4 ? b.SidewalkElevation * (1 - (path.Points.Count - 1 - i) / 3d) : 0;
                        path.Points[i].Z = ap.Points[ai].Z * (1 - t) + bp.Points[bi].Z * t + .08 + ramp;
                    }
                    if (WorldPathMetrics.Length(path) > .01)
                    {
                        Add(path, c.Id + ":sidewalk:" + side, a.Name + " → " + b.Name + " sidewalk " + side, "LimeGreen");
                    }
                }
                void Turns(Guid from, bool fromEnd, Guid to, bool toEnd, string direction)
                {
                    int number = 0;
                    foreach (var input in lanes[from].Where(l => l.Reverse != fromEnd))
                    {
                        foreach (var output in lanes[to].Where(l => l.Reverse == toEnd))
                        {
                            var p = input.Path.Points;
                            var q = output.Path.Points;
                            var tin = p[^1].Position - p[^2].Position;
                            var tout = q[1].Position - q[0].Position;
                            tin.Normalize();
                            tout.Normalize();
                            var turn = Curve(p[^1].Position, q[0].Position, tin, tout);
                            if (WorldPathMetrics.Length(turn) > .01)
                            {
                                Add(turn, c.Id + ":turn:" + direction + ":" + number++, block.Streets.Single(s => s.Id == from).Name + " → " + block.Streets.Single(s => s.Id == to).Name + " turn " + number, "Gold");
                            }
                        }
                    }
                }
            }
            else
            {
                var link = WorldPathSerialization.Read(WorldPathSerialization.Write(new[] { c.Link })).Single();
                Add(link, c.Id + ":link", c.Kind + " connection", c.Kind is "Sidewalk" or "Building entrance" ? "LimeGreen" : "Gold");
            }
        }
        // All local geometric work completes before the instance transform is applied.
        foreach (var path in result)
        {
            foreach (var point in path.Points)
            {
                var p = transform.Transform(point.Position);
                point.X = p.X;
                point.Y = p.Y;
                point.Z = p.Z;
            }
            path.StreetGeneratedFingerprint = Fingerprint(path);
        }
        return result;
        void Add(WorldPathDefinition path, string key, string name, string color)
        {
            path.PathId = Guid.NewGuid();
            path.StreetInstanceId = instanceId;
            path.StreetPathKey = key;
            path.Name = block.Name + " / " + name;
            path.Color = color;
            path.Seconds = Math.Max(2, WorldPathMetrics.Length(path) / (color == "LimeGreen" ? 4 : 25));
            result.Add(path);
        }
    }
    private static WorldPathDefinition Curve(Point3D start, Point3D end, Vector3D tin, Vector3D tout, double? reach = null)
    {
        var result = new WorldPathDefinition();
        double distance = reach ?? (end - start).Length * .45;
        var c1 = start + tin * distance;
        var c2 = end - tout * distance;
        for (int i = 0; i <= 24; i++)
        {
            double t = i / 24d;
            double u = 1 - t;
            result.Points.Add(new() { X = u * u * u * start.X + 3 * u * u * t * c1.X + 3 * u * t * t * c2.X + t * t * t * end.X, Y = u * u * u * start.Y + 3 * u * u * t * c1.Y + 3 * u * t * t * c2.Y + t * t * t * end.Y, Z = u * u * u * start.Z + 3 * u * u * t * c1.Z + 3 * u * t * t * c2.Z + t * t * t * end.Z });
        }
        return result;
    }
    public static string Fingerprint(WorldPathDefinition path)
    {
        string value = string.Join(";", path.Points.Select(p => string.Join(",", new[] { p.X, p.Y, p.Z }.Select(v => v.ToString("R", CultureInfo.InvariantCulture)))));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
    public static string Regenerate(WorldPathCollection paths, IEnumerable<WorldPathDefinition> generated, Guid instanceId, bool replaceEdited = false)
    {
        var entries = generated.ToList();
        int updated = 0;
        int preserved = 0;
        var existing = paths.Items.Where(p => p.StreetInstanceId == instanceId).ToArray();
        foreach (var candidate in entries)
        {
            var old = existing.FirstOrDefault(p => p.StreetPathKey == candidate.StreetPathKey);
            if (old is null)
            {
                paths.Items.Add(candidate);
                updated++;
                continue;
            }
            bool edited = old.Keyframes.Count > 0 || Fingerprint(old) != old.StreetGeneratedFingerprint;
            if (edited && !replaceEdited)
            {
                preserved++;
                continue;
            }
            // Bulk regeneration should not redraw every point on an already-current route.
            if (Fingerprint(old) == Fingerprint(candidate))
            {
                old.StreetGeneratedFingerprint = Fingerprint(old);
                updated++;
                continue;
            }
            // Preserve identity, target, duration, style and keyframes even when explicitly replacing coordinates.
            old.Points.Clear();
            foreach (var point in candidate.Points)
            {
                old.Points.Add(point);
            }
            old.StreetGeneratedFingerprint = Fingerprint(old);
            updated++;
        }
        foreach (var old in existing.Where(p => entries.All(e => e.StreetPathKey != p.StreetPathKey)))
        {
            if (old.Keyframes.Count > 0 || Fingerprint(old) != old.StreetGeneratedFingerprint)
            {
                preserved++;
            }
            else
            {
                paths.Items.Remove(old);
            }
        }
        return updated + " paths generated/updated; " + preserved + " edited/keyframed paths preserved. Use Replace path coordinates explicitly to update retained paths; keyframes remain.";
    }
}
