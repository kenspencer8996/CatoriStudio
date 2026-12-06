using System.Text.Json;
using CatoriInterfaces.Parts;
using ModelDesignerSharpDX.Parts;
using ModelDesignerSharpDX.Services;
namespace Parts3D.Checks;
public static class Part3DEmptySceneChecks
{
    public static void Run(Action<bool, string> check)
    {
        foreach (string input in new[] { null!, "", " \r\n\t", "[]", "{}", "null" })
        {
            var program = Part3DSceneDocument.Read(input);
            check(program.Recipes.Count == 0 && program.Assignments.Count == 0 && program.Stock.Count == 0 && Part3DSceneDocument.ReadInstances(input).Count == 0, "Absent or legacy scene data loads without an optional 3D parts program: " + JsonSerializer.Serialize(input));
        }
        var recipe = new Part3DRecipe { Name = "Retained part" };
        var saved = new Part3DProgram { Recipes = new() { recipe } };
        foreach (string input in new[] { null!, "", " \r\n\t", "[]" })
        {
            string json = Part3DSceneDocument.Write(input, saved);
            check(WorldPathSerialization.Read(json).Count == 0 && Part3DSceneDocument.Read(json).Recipes.Single().PartKey == recipe.PartKey, "Saving an empty scene creates valid paths and preserves its real part program: " + JsonSerializer.Serialize(input));
        }
        foreach (var read in new Action<string>[] { json => Part3DSceneDocument.Read(json), json => Part3DSceneDocument.ReadInstances(json), json => Part3DSceneDocument.Write(json, saved) })
        {
            bool rejected = false;
            try
            {
                read("{broken");
            }
            catch (JsonException)
            {
                rejected = true;
            }
            check(rejected, "Nonempty damaged scene JSON remains an explicit validation error");
        }
    }
}
