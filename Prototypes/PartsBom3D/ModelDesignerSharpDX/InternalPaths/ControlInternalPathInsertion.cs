using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathInsertion
{
    public static IReadOnlyList<WorldPathDefinition> Prepare(ModelWorld world, IReadOnlyList<WorldPathDefinition> paths, Guid externalId, Guid ownerId, ControlInternalPathDefinition definition, Guid sequenceId, double tolerance = .1)
    {
        if (!double.IsFinite(tolerance) || tolerance <= 0)
        {
            throw new ArgumentException("Connection tolerance must be positive feet.");
        }
        var result = WorldPathSerialization.Read(WorldPathSerialization.Write(paths));
        var before = result.Single(path => path.PathId == externalId);
        if (before.InternalTraversal is not null || before.IsPause || before.TargetInstanceId == Guid.Empty || before.TargetInstanceId == ownerId || before.OwnerInstanceId is not null)
        {
            throw new ArgumentException("Select an ordinary external route assigned to a separate traveler.");
        }
        var sequence = definition.Sequences.Single(sequence => sequence.SequenceId == sequenceId);
        ControlInternalPathConnections.Validate(definition, sequence);
        var frame = ControlInternalPathCoordinates.Frame(world.GetControl(ownerId), definition);
        var entrance = frame.Transform(ControlInternalPathConnections.Resolve(definition, sequence.Entrance));
        var exit = frame.Transform(ControlInternalPathConnections.Resolve(definition, sequence.Exit));
        double start = Project(before, entrance, tolerance);
        double end = Project(before, exit, tolerance);
        double length = Length(before);
        if (start <= .000001 || end >= length - .000001 || end <= start + .000001)
        {
            throw new ArgumentException("The external route must approach the entrance before the exit and continue beyond both connections.");
        }
        var after = WorldPathSerialization.Read(WorldPathSerialization.Write(new[] { before })).Single();
        after.PathId = Guid.NewGuid();
        after.Name += " after " + sequence.Name;
        after.StartConnection = new WorldPathControlConnection { ControlInstanceId = ownerId, DefinitionJson = ControlInternalPathPersistence.Write(definition), SequenceId = sequenceId, IsEntrance = false };
        after.EndConnection = before.EndConnection;
        before.EndConnection = new WorldPathControlConnection { ControlInstanceId = ownerId, DefinitionJson = after.StartConnection.DefinitionJson, SequenceId = sequenceId, IsEntrance = true };
        var inherited = new List<WorldPathKeyframe>();
        before.Keyframes.Clear();
        after.Keyframes.Clear();
        foreach (var keyframe in paths.Single(path => path.PathId == externalId).Keyframes)
        {
            double distance = keyframe.PositionPercent / 100 * length;
            var copy = ControlInternalPathActions.Copy(keyframe, keyframe.TargetInstanceId == Guid.Empty ? before.TargetInstanceId : keyframe.TargetInstanceId);
            copy.AutomaticOwnerInstanceId = keyframe.AutomaticOwnerInstanceId;
            if (distance < start)
            {
                copy.PositionPercent = distance / start * 100;
                before.Keyframes.Add(copy);
            }
            else if (distance > end)
            {
                copy.PositionPercent = (distance - end) / (length - end) * 100;
                after.Keyframes.Add(copy);
            }
            else
            {
                copy.PositionPercent = (distance - start) / (end - start) * 100;
                inherited.Add(copy);
            }
        }
        before.Points = new(Slice(before, 0, start, null, entrance));
        after.Points = new(Slice(paths.Single(path => path.PathId == externalId), end, length, exit, null));
        double originalSeconds = before.Seconds;
        before.Seconds = originalSeconds * start / length;
        after.Seconds = originalSeconds * (length - end) / length;
        before.InternalTraversal = new ControlInternalPathTraversal { ControlInstanceId = ownerId, SequenceId = sequenceId, ResumePathId = after.PathId, DefinitionJson = after.StartConnection.DefinitionJson, InheritedKeyframes = inherited };
        result.Add(after);
        WorldPathProgram.Validate(world, result);
        return result;
    }
    public static double Length(WorldPathDefinition path)
    {
        return path.Points.Zip(path.Points.Skip(1)).Sum(pair => (pair.Second.Position - pair.First.Position).Length);
    }
    private static double Project(WorldPathDefinition path, Point3D point, double tolerance)
    {
        var candidates = new List<double>();
        double distance = 0;
        foreach (var pair in path.Points.Zip(path.Points.Skip(1)))
        {
            var direction = pair.Second.Position - pair.First.Position;
            double length = direction.Length;
            if (length <= .000001)
            {
                throw new ArgumentException("External path segments must be distinct.");
            }
            double ratio = Math.Clamp(Vector3D.DotProduct(point - pair.First.Position, direction) / (length * length), 0, 1);
            if ((point - (pair.First.Position + direction * ratio)).Length <= tolerance)
            {
                double position = distance + ratio * length;
                if (!candidates.Any(candidate => Math.Abs(candidate - position) <= .000001))
                {
                    candidates.Add(position);
                }
            }
            distance += length;
        }
        return candidates.Count == 1 ? candidates[0] : throw new ArgumentException("Each connection must meet one unambiguous position on the external path within the tolerance.");
    }
    private static IEnumerable<WorldPathPoint> Slice(WorldPathDefinition path, double start, double end, Point3D? first, Point3D? last)
    {
        double distance = 0;
        if (first is Point3D begin)
        {
            yield return Point(begin);
        }
        for (int index = 0; index < path.Points.Count; index++)
        {
            if (index > 0)
            {
                distance += (path.Points[index].Position - path.Points[index - 1].Position).Length;
            }
            if (distance >= start && distance <= end && (first is null || distance > start + .000001) && (last is null || distance < end - .000001))
            {
                yield return Point(path.Points[index].Position);
            }
        }
        if (last is Point3D finish)
        {
            yield return Point(finish);
        }
    }
    private static WorldPathPoint Point(Point3D value)
    {
        return new WorldPathPoint { X = value.X, Y = value.Y, Z = value.Z };
    }
}
