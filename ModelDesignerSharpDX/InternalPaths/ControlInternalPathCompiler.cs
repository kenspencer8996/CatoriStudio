using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathCompiler
{
    public static IReadOnlyList<ControlInternalPathStepPlan> Compile(ControlInternalPathDefinition definition, Guid sequenceId, Guid ownerId, Guid travelerId)
    {
        if (definition.Paths.Select(path => path.PathId).Distinct().Count() != definition.Paths.Count
            || definition.Paths.Any(path => path.PathId == Guid.Empty || string.IsNullOrWhiteSpace(path.Name)))
        {
            throw new ArgumentException("Internal paths require unique identifiers and names.");
        }
        var sequence = definition.Sequences.SingleOrDefault(item => item.SequenceId == sequenceId)
            ?? throw new ArgumentException("Choose an internal path sequence.");
        if (sequence.Steps.Count == 0 || sequence.Steps.Any(step => step.StepId == Guid.Empty)
            || sequence.Steps.Select(step => step.StepId).Distinct().Count() != sequence.Steps.Count)
        {
            throw new ArgumentException("A sequence requires one or more uniquely identified steps.");
        }
        ControlInternalPathActions.Validate(sequence.Events, null);
        var result = new List<ControlInternalPathStepPlan>();
        Point3D? previous = null;
        var direction = new Vector3D(1, 0, 0);
        double elapsed = 0;
        foreach (var step in sequence.Steps)
        {
            ControlInternalPathActions.Validate(step.Events, step);
            var route = new WorldPathDefinition { Name = step.Name, OwnerInstanceId = ownerId, TargetInstanceId = travelerId, Seconds = step.Seconds };
            if (step.Kind == ControlInternalPathStepKind.Movement)
            {
                var source = definition.Paths.SingleOrDefault(path => path.PathId == step.PathId)
                    ?? throw new ArgumentException("Movement step '" + step.Name + "' requires a path.");
                if (source.Points.Count < 2 || source.Points.Zip(source.Points.Skip(1)).Any(pair => (pair.First.Position - pair.Second.Position).Length <= .000001))
                {
                    throw new ArgumentException("Movement path '" + source.Name + "' requires at least two distinct consecutive points.");
                }
                if (previous is Point3D end && (source.Points[0].Position - end).Length > .001)
                {
                    throw new ArgumentException("Connect the start of '" + source.Name + "' to the preceding step's endpoint.");
                }
                foreach (var point in source.Points)
                {
                    route.Points.Add(new WorldPathPoint { X = point.X, Y = point.Y, Z = point.Z });
                }
                foreach (var frame in source.Keyframes)
                {
                    route.Keyframes.Add(ControlInternalPathActions.Copy(frame, ownerId));
                }
                previous = source.Points[^1].Position;
                direction = source.Points[^1].Position - source.Points[^2].Position;
            }
            else if (step.Kind == ControlInternalPathStepKind.Pause)
            {
                if (previous is not Point3D position)
                {
                    throw new ArgumentException("A pause requires a preceding movement position.");
                }
                route.IsPause = true;
                route.PauseDirectionX = direction.X;
                route.PauseDirectionY = direction.Y;
                route.PauseDirectionZ = direction.Z;
                route.Points.Add(new WorldPathPoint { X = position.X, Y = position.Y, Z = position.Z });
                route.Points.Add(new WorldPathPoint { X = position.X, Y = position.Y, Z = position.Z });
            }
            else
            {
                throw new ArgumentException("Unknown internal step type.");
            }
            foreach (var frame in step.Keyframes)
            {
                route.Keyframes.Add(ControlInternalPathActions.Copy(frame, ownerId));
            }
            result.Add(new ControlInternalPathStepPlan(step.StepId, step.Name, step.Kind, elapsed, route));
            elapsed += route.Seconds;
            if (!double.IsFinite(elapsed) || elapsed > TimeSpan.MaxValue.TotalSeconds)
            {
                throw new ArgumentException("The sequence duration is too large.");
            }
        }
        return result;
    }
}
