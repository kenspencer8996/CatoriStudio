using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathConnections
{
    public static Point3D Resolve(ControlInternalPathDefinition definition, ControlInternalPathConnection? connection)
    {
        if (connection is null || connection.ConnectionId == Guid.Empty || string.IsNullOrWhiteSpace(connection.Name))
        {
            throw new ArgumentException("Designate named entrance and exit connection points first.");
        }
        var path = definition.Paths.SingleOrDefault(path => path.PathId == connection.PathId);
        if (path is null || connection.PointIndex < 0 || connection.PointIndex >= path.Points.Count)
        {
            throw new ArgumentException("A connection references a missing path point. Redesignate the sequence endpoints.");
        }
        return path.Points[connection.PointIndex].Position;
    }
    public static void Validate(ControlInternalPathDefinition definition, ControlInternalPathSequence sequence)
    {
        var plan = ControlInternalPathCompiler.Compile(definition, sequence.SequenceId, Guid.NewGuid(), Guid.NewGuid());
        if ((Resolve(definition, sequence.Entrance) - plan[0].Path.Points[0].Position).Length > .000001
            || (Resolve(definition, sequence.Exit) - plan[^1].Path.Points[^1].Position).Length > .000001
            || sequence.Entrance!.ConnectionId == sequence.Exit!.ConnectionId)
        {
            throw new ArgumentException("Entrance and exit must identify distinct connections at the sequence's first and last positions.");
        }
    }
    public static void Designate(ControlInternalPathDefinition definition, ControlInternalPathSequence sequence)
    {
        _ = ControlInternalPathCompiler.Compile(definition, sequence.SequenceId, Guid.NewGuid(), Guid.NewGuid());
        var first = definition.Paths.Single(path => path.PathId == sequence.Steps.First(step => step.Kind == ControlInternalPathStepKind.Movement).PathId);
        var last = definition.Paths.Single(path => path.PathId == sequence.Steps.Last(step => step.Kind == ControlInternalPathStepKind.Movement).PathId);
        sequence.Entrance = new ControlInternalPathConnection { Name = "Entrance", PathId = first.PathId, PointIndex = 0 };
        sequence.Exit = new ControlInternalPathConnection { Name = "Exit", PathId = last.PathId, PointIndex = last.Points.Count - 1 };
    }
}
