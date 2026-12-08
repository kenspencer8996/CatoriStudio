using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldRouteProgram
{
    public const double ConnectionTolerance = .5;
    public static bool CanConnect(WorldPathDefinition from, WorldPathDefinition to) => from.PathId != to.PathId
        && from.InternalTraversal is null && to.InternalTraversal is null && from.Points.Count >= 2 && to.Points.Count >= 2
        && (from.Points[^1].Position - to.Points[0].Position).Length <= ConnectionTolerance;
    public static IEnumerable<Guid> References(WorldPathDefinition path)
    {
        if (path.NextPathId is Guid next) yield return next;
        if (path.RouteSet is not null)
            foreach (var id in path.RouteSet.Routes.SelectMany(r => r.PathIds.Skip(1))) yield return id;
    }
    public static HashSet<Guid> TemplateIds(IEnumerable<WorldPathDefinition> paths) => paths.SelectMany(References).ToHashSet();
    public static void Validate(IReadOnlyList<WorldPathDefinition> paths)
    {
        var byId = paths.ToDictionary(p => p.PathId);
        foreach (var path in paths)
        {
            if (path.NextPathId is not null)
            {
                var visited = new HashSet<Guid> { path.PathId };
                var current = path;
                while (current.NextPathId is Guid next)
                {
                    if (!visited.Add(next)) throw new ArgumentException("Path connections contain a cycle. Use a finite route instead.");
                    var destination = Get(byId, next);
                    Join(current, destination);
                    current = destination;
                }
            }
            if (path.RouteSet is not { } set) continue;
            if (set.Mode is not ("Alternate" or "Random" or "First route") || set.Routes is null || set.Routes.Count == 0)
                throw new ArgumentException("Choose a route selection mode and add at least one alternative.");
            foreach (var route in set.Routes)
            {
                if (route is null || string.IsNullOrWhiteSpace(route.Name) || route.PathIds is null || route.PathIds.Count == 0
                    || route.PathIds[0] != path.PathId || route.PathIds.Distinct().Count() != route.PathIds.Count)
                    throw new ArgumentException("Each named alternative must start with its start path and contain no repeated segments.");
                var legs = route.PathIds.Select(id => Get(byId, id)).ToArray();
                if (legs.Any(p => p.InternalTraversal is not null)) throw new ArgumentException("Use the internal-control path designer for routes through control interiors.");
                for (int i = 1; i < legs.Length; i++) Join(legs[i - 1], legs[i]);
            }
        }
    }
    private static WorldPathDefinition Get(IReadOnlyDictionary<Guid, WorldPathDefinition> paths, Guid id) => paths.GetValueOrDefault(id)
        ?? throw new ArgumentException("A connected path is missing. Open Connections / route sets to repair the route.");
    private static void Join(WorldPathDefinition from, WorldPathDefinition to)
    {
        if (!CanConnect(from, to)) throw new ArgumentException($"'{from.Name}' does not meet the start of '{to.Name}'. Select matching direction arrows; endpoints must be within {ConnectionTolerance} ft.");
    }
    public static List<WorldPathDefinition> Compile(WorldPathDefinition root, IReadOnlyList<WorldPathDefinition> paths, int alternative)
    {
        var byId = paths.ToDictionary(p => p.PathId);
        var selected = new List<WorldPathDefinition>();
        if (root.RouteSet is { } set)
            selected.AddRange(set.Routes[alternative].PathIds.Select(id => Get(byId, id)));
        else
        {
            var current = root;
            selected.Add(current);
            while (current.NextPathId is Guid next) { current = Get(byId, next); selected.Add(current); }
        }
        if (root.TargetInstanceId == Guid.Empty) throw new ArgumentException("Assign a car or other world model to the start path before playback.");
        if (selected.Any(p => p.TargetInstanceId != Guid.Empty && p.TargetInstanceId != root.TargetInstanceId))
            throw new ArgumentException("A route segment is assigned to another model. Leave shared continuation segments unassigned.");
        var result = WorldPathSerialization.Read(WorldPathSerialization.Write(selected));
        for (int i = 0; i < result.Count; i++)
        {
            result[i].PathId = i == 0 ? root.PathId : Guid.NewGuid();
            result[i].TargetInstanceId = root.TargetInstanceId;
            result[i].RouteSet = null;
            result[i].RouteSetNextIndex = 0;
        }
        for (int i = 0; i < result.Count; i++) result[i].NextPathId = i + 1 < result.Count ? result[i + 1].PathId : null;
        return result;
    }
    public static double TurnAngle(WorldPathDefinition from, WorldPathDefinition to)
    {
        var a = from.Points[^1].Position - from.Points[^2].Position;
        var b = to.Points[^1].Position - to.Points[Math.Max(0, to.Points.Count - 2)].Position;
        return Math.Atan2(a.X * b.Y - a.Y * b.X, a.X * b.X + a.Y * b.Y) * 180 / Math.PI;
    }
}
