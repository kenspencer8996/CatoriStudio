using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class WorldStreetPathConnections
{
    public static string Connect(IReadOnlyList<WorldPathDefinition> paths)
    {
        var roads = paths.Where(path => path.StreetInstanceId is not null && path.Color != "LimeGreen"
            && path.InternalTraversal is null && path.Points.Count >= 2).ToArray();
        int connected = 0;
        int ambiguous = 0;
        int cycles = 0;
        foreach (var from in roads)
        {
            if (from.NextPathId is not null || from.RouteSet is not null)
            {
                continue;
            }
            var matches = roads.Where(to => WorldRouteProgram.CanConnect(from, to)
                && (to.TargetInstanceId == Guid.Empty || from.TargetInstanceId == Guid.Empty || from.TargetInstanceId == to.TargetInstanceId)).ToArray();
            if (matches.Length > 1)
            {
                ambiguous++;
                continue;
            }
            if (matches.Length == 0)
            {
                continue;
            }
            var next = matches[0];
            if (Reaches(next.PathId, from.PathId, paths))
            {
                cycles++;
                continue;
            }
            from.NextPathId = next.PathId;
            connected++;
        }
        return connected + " street path connections added; " + ambiguous + " junctions need a turn selected in Connections / route sets; "
            + cycles + " loop-closing connections left open. Existing connections and route sets were preserved. Save the view to keep these changes.";
    }

    private static bool Reaches(Guid start, Guid destination, IReadOnlyList<WorldPathDefinition> paths)
    {
        var byId = paths.ToDictionary(path => path.PathId);
        var pending = new Stack<Guid>();
        var seen = new HashSet<Guid>();
        pending.Push(start);
        while (pending.TryPop(out var id))
        {
            if (id == destination)
            {
                return true;
            }
            if (seen.Add(id) && byId.TryGetValue(id, out var path))
            {
                foreach (var next in WorldRouteProgram.References(path))
                {
                    pending.Push(next);
                }
            }
        }
        return false;
    }
}
