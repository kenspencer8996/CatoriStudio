using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class WorldPlaybackSelection
{
    public static List<WorldPathDefinition> Roots(IReadOnlyList<WorldPathDefinition> requested, IReadOnlyList<WorldPathDefinition> available)
    {
        var continuations = requested.Where(path => path.InternalTraversal is not null).Select(path => path.InternalTraversal!.ResumePathId).ToHashSet();
        if (requested.Count > 1)
        {
            continuations.UnionWith(WorldRouteProgram.TemplateIds(available));
            continuations.UnionWith(available.Where(path => path.TargetInstanceId != Guid.Empty).SelectMany(WorldPathStartAction.Frames).Where(frame => frame.Action == WorldPathStartAction.Name && frame.StartPathId is not null).Select(frame => frame.StartPathId!.Value));
        }
        return requested.Where(path => path.TargetInstanceId != Guid.Empty && !continuations.Contains(path.PathId)).ToList();
    }

    public static List<WorldPathDefinition> Scope(IReadOnlyList<WorldPathDefinition> roots, IReadOnlyList<WorldPathDefinition> available)
    {
        var byId = available.ToDictionary(path => path.PathId);
        foreach (var root in roots)
        {
            byId[root.PathId] = root;
        }
        var result = new List<WorldPathDefinition>();
        var visited = new HashSet<Guid>();
        var pending = new Queue<WorldPathDefinition>(roots);
        while (pending.TryDequeue(out var path))
        {
            if (!visited.Add(path.PathId))
            {
                continue;
            }
            result.Add(path);
            var references = WorldRouteProgram.References(path).Concat(WorldPathStartAction.References(path)).ToList();
            if (path.InternalTraversal is { } internalRoute)
            {
                references.Add(internalRoute.ResumePathId);
            }
            foreach (var reference in references)
            {
                if (!byId.TryGetValue(reference, out var next))
                {
                    throw new ArgumentException("Path '" + path.Name + "' references a missing connection. Repair it in Connections / route sets.");
                }
                pending.Enqueue(next);
            }
        }
        return result;
    }
}
