using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class WorldPathStartProgram
{
    public static void Validate(ModelWorld models, IReadOnlyList<WorldPathDefinition> paths)
    {
        var byId = paths.ToDictionary(path => path.PathId);
        foreach (var path in paths)
        {
            foreach (var frame in WorldPathStartAction.Frames(path))
            {
                var targetId = frame.TargetInstanceId == Guid.Empty ? path.EffectiveActionTargetInstanceId : frame.TargetInstanceId;
                if (targetId != Guid.Empty)
                {
                    WorldModelActionCatalog.Validate(models.GetControl(targetId), new[] { frame });
                }
                if (frame.Action != WorldPathStartAction.Name)
                {
                    continue;
                }
                if (frame.StartPathId is not Guid id || !byId.TryGetValue(id, out var next))
                {
                    throw new ArgumentException("Start path keyframe on '" + path.Name + "' needs an existing path.");
                }
                if (next.TargetInstanceId == Guid.Empty || next.TargetInstanceId != targetId)
                {
                    throw new ArgumentException("The path started by '" + path.Name + "' must be assigned to the selected keyframe target.");
                }
                if (path.TargetInstanceId == targetId)
                {
                    throw new ArgumentException("Start path must target another model. Use Connections / route sets for the same model.");
                }
            }
        }
        var active = new HashSet<Guid>();
        var complete = new HashSet<Guid>();
        foreach (var path in paths)
        {
            Visit(path.PathId, byId, active, complete);
        }
    }

    private static void Visit(Guid id, IReadOnlyDictionary<Guid, WorldPathDefinition> paths, HashSet<Guid> active, HashSet<Guid> complete)
    {
        if (complete.Contains(id))
        {
            return;
        }
        if (!active.Add(id))
        {
            throw new ArgumentException("Circular path triggers or connections are not allowed.");
        }
        var path = paths[id];
        var references = WorldRouteProgram.References(path).Concat(WorldPathStartAction.References(path));
        if (path.InternalTraversal is { } traversal)
        {
            references = references.Append(traversal.ResumePathId);
        }
        foreach (var next in references)
        {
            Visit(next, paths, active, complete);
        }
        active.Remove(id);
        complete.Add(id);
    }
}
