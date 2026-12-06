namespace ModelDesignerSharpDX.Models;
public sealed class WorldObjectClipboardData
{
    public CatoriInterfaces.Parts.Part3DProgram? PartProgram { get; set; }
    public int Version
    {
        get;
        set;
    } = 1;
    public List<WorldModelInstance> Models
    {
        get;
        set;
    } = new();
    public List<WorldPathDefinition> Paths
    {
        get;
        set;
    } = new();
}
