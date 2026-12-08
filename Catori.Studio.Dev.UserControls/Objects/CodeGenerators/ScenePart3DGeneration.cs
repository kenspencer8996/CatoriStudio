using Catori.Studio.Dev.Data.Entities;
using ModelDesignerSharpDX.Parts;
using ModelDesignerSharpDX.Services;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class ScenePart3DGeneration
{
    public static string Initializers(ViewSceneEntity scene, string target, bool room)
    {
        string json = string.IsNullOrWhiteSpace(scene.Scene3DJson) ? "{}" : scene.Scene3DJson;
        var program = Part3DSceneDocument.Read(json);
        var assets = SceneWorldDocument.ReadModels(json).Select(model => model.ModelPath)
            .Concat(program.Recipes.Where(recipe => recipe.Visual is not null).Select(recipe => recipe.Visual!.ModelPath));
        string defaults = InternalPathDefaultGeneration.Initializers(assets);
        string setup = Part3DGeneration.Initializers(program, room ? target + ".WorldEditor" : target);
        if (string.IsNullOrEmpty(setup))
        {
            return defaults;
        }
        return defaults + target + ".Loaded += (_, _) =>" + Environment.NewLine + "{" + Environment.NewLine + setup + "};" + Environment.NewLine;
    }
}
