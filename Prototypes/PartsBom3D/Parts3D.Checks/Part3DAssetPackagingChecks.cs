using System.IO;
using System.Text.Json;
using CatoriInterfaces.Parts;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Parts;
namespace Parts3D.Checks;
public static class Part3DAssetPackagingChecks
{
    public static void Run(Action<bool, string> check)
    {
        string source = Path.GetFullPath("Parts3DAcceptance/ObjSource");
        string target = Path.GetFullPath("Parts3DAcceptance/ObjDeployment");
        Directory.CreateDirectory(source);
        Directory.CreateDirectory(target);
        File.Copy("ModelDesignerSharpDX/Images/path-new.png", Path.Combine(source, "texture.png"), true);
        File.WriteAllText(Path.Combine(source, "part.mtl"), "newmtl part\nKd 1 1 1\nmap_Kd texture.png\n");
        string model = Path.Combine(source, "part.obj");
        File.WriteAllText(model, "mtllib part.mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nv 0 0 1\nv 1 0 1\nv 1 1 1\nv 0 1 1\nusemtl part\nf 1 2 3 4\nf 5 8 7 6\nf 1 5 6 2\nf 2 6 7 3\nf 3 7 8 4\nf 4 8 5 1\n");
        var recipe = new Part3DRecipe { Name = "ImportedPhysicalPart", Visual = new Part3DVisual { ModelPath = model, SourceYUp = false, LengthFeet = 4, WidthFeet = 2, HeightFeet = 1 } };
        var program = new Part3DProgram { Recipes = new() { recipe } };
        var assets = new GenerationAssetPackager(target, source);
        string json = assets.PrepareValue(Part3DDocuments.Write(program));
        var packaged = Part3DDocuments.Read(json);
        string relative = packaged.Recipes[0].Visual!.ModelPath;
        check(!Path.IsPathRooted(relative) && File.Exists(Path.Combine(target, relative)) && Directory.GetFiles(target, "*.mtl", SearchOption.AllDirectories).Length == 1 && Directory.GetFiles(target, "*.png", SearchOption.AllDirectories).Length == 1, "Part catalog export packages OBJ geometry, MTL and textures using relative deployment references");
        packaged.Recipes[0].Visual!.ModelPath = Path.Combine(target, relative);
        var instances = Part3DInstances.Prepare(packaged, recipe.PartKey, new());
        using var control = new ModelInstanceControl(instances[0]);
        var bounds = control.LocalBounds;
        check(Math.Abs(bounds.SizeX * instances[0].ScaleX - 4) < .00001 && Math.Abs(bounds.SizeY * instances[0].ScaleY - 2) < .00001 && Math.Abs(bounds.SizeZ * instances[0].ScaleZ - 1) < .00001, "A packaged imported OBJ remains a physical 3D object at the authored dimensions");
        string emitted = assets.PrepareCSharp(Part3DGeneration.Initializers(program, "world"));
        check(emitted.Contains("GeneratedDeploymentRuntime.Resolve") && !emitted.Contains(model, StringComparison.OrdinalIgnoreCase), "Generated part definitions resolve packaged assets without absolute authoring paths");
    }
}
