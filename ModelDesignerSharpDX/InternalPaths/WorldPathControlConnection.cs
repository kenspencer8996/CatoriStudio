using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class WorldPathControlConnection
{
    public Guid ControlInstanceId {
        get;
        set;
    }
    public Guid SequenceId {
        get;
        set;
    }
    public string DefinitionJson {
        get;
        set;
    } = "";
    public bool IsEntrance {
        get;
        set;
    }
    public Point3D Resolve(ModelWorld world)
    {
        var definition = ControlInternalPathPersistence.Read(DefinitionJson);
        var sequence = definition.Sequences.Single(sequence => sequence.SequenceId == SequenceId);
        var position = ControlInternalPathConnections.Resolve(definition, IsEntrance ? sequence.Entrance : sequence.Exit);
        return ControlInternalPathCoordinates.Frame(world.GetControl(ControlInstanceId), definition).Transform(position);
    }
}
