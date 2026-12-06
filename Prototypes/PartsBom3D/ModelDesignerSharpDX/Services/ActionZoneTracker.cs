using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;

/// <summary>Detects entry, including a fast movement crossing a narrow doorway zone.</summary>
public sealed class ActionZoneTracker
{
    private readonly Dictionary<Guid, Point3D> previous = new();
    public event Action<ActionZone, Guid>? Entered;

    public void Reset()
    {
        previous.Clear();
    }

    public void Update(IEnumerable<ActionZone> zones, IEnumerable<ActionZoneAvatar> avatars)
    {
        var current = avatars.ToList();
        var present = current.Select(avatar => avatar.Id).ToHashSet();
        foreach (var id in previous.Keys.Where(id => !present.Contains(id)).ToArray())
        {
            previous.Remove(id);
        }
        foreach (var avatar in current)
        {
            if (previous.TryGetValue(avatar.Id, out var start))
            {
                ActionZone? first = null;
                double fraction = double.PositiveInfinity;
                foreach (var zone in zones.Where(zone => zone.Enabled && (zone.HasView || zone.HasAction)))
                {
                    if (!Contains(zone, start) && Entry(zone, start, avatar.Position) is double hit && hit < fraction)
                    {
                        first = zone;
                        fraction = hit;
                    }
                }
                previous[avatar.Id] = avatar.Position;
                if (first is not null)
                {
                    Entered?.Invoke(first, avatar.Id);
                }
            }
            else
            {
                previous[avatar.Id] = avatar.Position;
            }
        }
    }

    public static bool Contains(ActionZone zone, Point3D point)
    {
        return point.X >= Math.Min(zone.X1, zone.X2) && point.X <= Math.Max(zone.X1, zone.X2)
            && point.Y >= Math.Min(zone.Y1, zone.Y2) && point.Y <= Math.Max(zone.Y1, zone.Y2)
            && point.Z >= zone.FloorZ - .15 && point.Z <= zone.FloorZ + zone.Height;
    }

    private static double? Entry(ActionZone zone, Point3D start, Point3D finish)
    {
        if (!double.IsFinite(finish.X) || !double.IsFinite(finish.Y) || !double.IsFinite(finish.Z))
        {
            return null;
        }
        double enter = 0;
        double exit = 1;
        if (Slab(start.X, finish.X, Math.Min(zone.X1, zone.X2), Math.Max(zone.X1, zone.X2), ref enter, ref exit)
            && Slab(start.Y, finish.Y, Math.Min(zone.Y1, zone.Y2), Math.Max(zone.Y1, zone.Y2), ref enter, ref exit)
            && Slab(start.Z, finish.Z, zone.FloorZ - .15, zone.FloorZ + zone.Height, ref enter, ref exit))
        {
            return enter;
        }
        return null;
    }

    private static bool Slab(double start, double finish, double min, double max, ref double enter, ref double exit)
    {
        double delta = finish - start;
        if (Math.Abs(delta) < 1e-12)
        {
            return start >= min && start <= max;
        }
        double a = (min - start) / delta;
        double b = (max - start) / delta;
        enter = Math.Max(enter, Math.Min(a, b));
        exit = Math.Min(exit, Math.Max(a, b));
        return enter <= exit;
    }
}
