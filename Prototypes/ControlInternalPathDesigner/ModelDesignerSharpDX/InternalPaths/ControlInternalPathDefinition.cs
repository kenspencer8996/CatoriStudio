using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathDefinition
{
    public int Version
    {
        get;
        set;
    } = 1;
    [System.Text.Json.Serialization.JsonRequired]
    public Guid DefinitionId
    {
        get;
        set;
    } = Guid.NewGuid();
    public string Name
    {
        get;
        set;
    } = "Internal paths";
    public WorldModelInstance Control
    {
        get;
        set;
    } = new();
    public double ReferenceScaleX
    {
        get;
        set;
    } = 1;
    public double ReferenceScaleY
    {
        get;
        set;
    } = 1;
    public double ReferenceScaleZ
    {
        get;
        set;
    } = 1;
    public System.Collections.ObjectModel.ObservableCollection<ControlInternalPathSequence> Sequences
    {
        get;
        set;
    } = new();
    public List<ControlInternalPath> Paths
    {
        get;
        set;
    } = new();
}
