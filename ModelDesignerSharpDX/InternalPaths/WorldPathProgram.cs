using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public static class WorldPathProgram
{
    public static void Validate(ModelWorld world, IReadOnlyList<WorldPathDefinition> paths)
    {
        WorldPathSerialization.Validate(paths);
        WorldRouteProgram.Validate(paths);
        var destinations = paths.Where(path => path.InternalTraversal is not null).Select(path => path.InternalTraversal!.ResumePathId).ToArray();
        if (destinations.Distinct().Count() != destinations.Length)
        {
            throw new ArgumentException("A continuation route cannot have multiple predecessors.");
        }
        foreach (var path in paths)
        {
            var visited = new HashSet<Guid>();
            var current = path;
            while (current.InternalTraversal is { } link)
            {
                if (!visited.Add(current.PathId))
                {
                    throw new ArgumentException("Connected routes cannot contain cycles.");
                }
                var next = paths.SingleOrDefault(item => item.PathId == link.ResumePathId)
                    ?? throw new ArgumentException("A connected route is missing its continuation.");
                if (current.TargetInstanceId == Guid.Empty || current.TargetInstanceId != next.TargetInstanceId || current.TargetInstanceId == link.ControlInstanceId)
                {
                    throw new ArgumentException("Connected routes require the same separate traveler.");
                }
                if (current.Points.Count < 2 || next.Points.Count < 2 || link.InheritedKeyframes is null)
                {
                    throw new ArgumentException("Connected routes require complete geometry and keyframe collections.");
                }
                var definition = ControlInternalPathPersistence.Read(link.DefinitionJson);
                var sequence = definition.Sequences.Single(item => item.SequenceId == link.SequenceId);
                ControlInternalPathConnections.Validate(definition, sequence);
                var plan = ControlInternalPathCompiler.Compile(definition, link.SequenceId, link.ControlInstanceId, current.TargetInstanceId);
                ControlInternalPathInheritedKeyframes.Apply(plan, link.InheritedKeyframes, current.TargetInstanceId);
                ControlInternalPathActionValidation.Validate(world, link.ControlInstanceId, sequence, plan);
                var frame = ControlInternalPathCoordinates.Frame(world.GetControl(link.ControlInstanceId), definition);
                if ((current.Points[^1].Position - frame.Transform(ControlInternalPathConnections.Resolve(definition, sequence.Entrance))).Length > .001
                    || (next.Points[0].Position - frame.Transform(ControlInternalPathConnections.Resolve(definition, sequence.Exit))).Length > .001)
                {
                    throw new ArgumentException("External route endpoints must connect to the control's entrance and exit.");
                }
                current = next;
            }
        }
    }
    public static void RefreshConnections(ModelWorld world, IEnumerable<WorldPathDefinition> paths)
    {
        foreach (var path in paths)
        {
            if (path.Points.Count < 2)
            {
                continue;
            }
            if (path.StartConnection is { } start)
            {
                Set(path.Points[0], start.Resolve(world));
            }
            if (path.EndConnection is { } end)
            {
                Set(path.Points[^1], end.Resolve(world));
            }
        }
    }
    private static void Set(WorldPathPoint point, System.Windows.Media.Media3D.Point3D value)
    {
        point.X = value.X;
        point.Y = value.Y;
        point.Z = value.Z;
    }
}
