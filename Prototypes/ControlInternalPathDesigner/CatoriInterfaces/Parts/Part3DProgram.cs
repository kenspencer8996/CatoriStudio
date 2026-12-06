namespace CatoriInterfaces.Parts;
public sealed class Part3DProgram
{
    public int Version {
        get;
        set;
    } = 1;
    public List<Part3DRecipe> Recipes {
        get;
        set;
    } = new();
    public List<Part3DAssignment> Assignments {
        get;
        set;
    } = new();
    public List<Part3DStock> Stock {
        get;
        set;
    } = new();
}
