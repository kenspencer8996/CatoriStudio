using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathTraversal
{
    public Guid ControlInstanceId {
        get;
        set;
    }
    public Guid SequenceId {
        get;
        set;
    }
    public Guid ResumePathId {
        get;
        set;
    }
    public string DefinitionJson {
        get;
        set;
    } = "";
    public List<WorldPathKeyframe> InheritedKeyframes {
        get;
        set;
    } = new();
}
