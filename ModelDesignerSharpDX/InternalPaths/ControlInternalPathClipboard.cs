using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathClipboard
{
    public static void Remap(IEnumerable<WorldPathDefinition> paths, IReadOnlyDictionary<Guid, Guid> models, IReadOnlyDictionary<Guid, Guid> pathIds)
    {
        foreach (var path in paths)
        {
            foreach (var frame in ModelDesignerSharpDX.Services.WorldPathStartAction.Frames(path).Where(frame => frame.Action == ModelDesignerSharpDX.Services.WorldPathStartAction.Name))
            {
                if (frame.StartPathId is not Guid startId || !pathIds.TryGetValue(startId, out var newStart)
                    || !models.ContainsKey(frame.TargetInstanceId))
                {
                    throw new ArgumentException("Copy the Start path keyframe's target control and its path together.");
                }
                frame.StartPathId = newStart;
            }
            if (path.NextPathId is Guid nextPath) path.NextPathId = pathIds.TryGetValue(nextPath, out var newNext) ? newNext : throw new ArgumentException("Copy the complete connected route.");
            if (path.RouteSet is { } set)
                foreach (var route in set.Routes)
                    route.PathIds = route.PathIds.Select(id => pathIds.TryGetValue(id, out var mapped) ? mapped : throw new ArgumentException("Copy all route set alternatives together.")).ToList();
            foreach (var connection in new[] { path.StartConnection, path.EndConnection }.OfType<WorldPathControlConnection>())
            {
                if (!models.TryGetValue(connection.ControlInstanceId, out Guid owner))
                {
                    throw new ArgumentException("Copy the linked control and traveler together to preserve their internal path connections.");
                }
                connection.ControlInstanceId = owner;
            }
            if (path.InternalTraversal is { } link)
            {
                if (!models.TryGetValue(link.ControlInstanceId, out Guid owner) || !pathIds.TryGetValue(link.ResumePathId, out Guid next))
                {
                    throw new ArgumentException("Copy the linked control, traveler and complete route together.");
                }
                link.ControlInstanceId = owner;
                link.ResumePathId = next;
                foreach (var frame in link.InheritedKeyframes)
                {
                    if (frame.TargetInstanceId != Guid.Empty)
                    {
                        if (!models.TryGetValue(frame.TargetInstanceId, out Guid target))
                        {
                            throw new ArgumentException("Include inherited keyframe targets when copying a connected route.");
                        }
                        frame.TargetInstanceId = target;
                    }
                }
            }
        }
    }
}

