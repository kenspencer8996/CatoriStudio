using System.Globalization;
using System.IO;
using System.Text;
using Catori.Studio.Dev.Data.Entities;
using HelixToolkit.SharpDX;
using ModelDesignerSharpDX.Services;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class ModelSceneGeneration
{
    public static string Initializers(ViewSceneEntity scene, string canvasName)
    {
        var output = new StringBuilder();
        foreach (var model in ModelSceneDocument.ReadModels(scene.Scene3DJson))
        {
            using var imported = GlbModelLoader.Load(model.ModelPath);
            var names = imported.Scene.Animations?.CreateAnimationUpdaters().Keys ?? Enumerable.Empty<string>();
            string actionsPath = string.IsNullOrWhiteSpace(model.ActionsPath) ? ModelActionMap.SidecarPath(model.ModelPath) : model.ActionsPath;
            var actions = new ModelActionMap();
            actions.Load(actionsPath, names);
            if (model.PlayOnStart)
            {
                actions.Resolve(model.ActionName, names);
            }
            string target = "_view." + canvasName + "UserControl";
            string id = "new System.Guid(" + Literal(model.Id.ToString()) + ")";
            output.AppendLine(target + ".Models.Add(new ModelDesignerSharpDX.Models.ModelPlacement");
            output.AppendLine("{");
            output.AppendLine("    Id = " + id + ",");
            output.AppendLine("    Name = " + Literal(model.Name) + ",");
            output.AppendLine("    ModelPath = " + Literal(Path.GetFullPath(model.ModelPath)) + ",");
            output.AppendLine("    ActionsPath = " + Literal(Path.GetFullPath(actionsPath)) + ",");
            output.AppendLine("    X = " + model.X.ToString("R", CultureInfo.InvariantCulture) + ",");
            output.AppendLine("    Y = " + model.Y.ToString("R", CultureInfo.InvariantCulture) + ",");
            output.AppendLine("    Z = " + model.Z.ToString("R", CultureInfo.InvariantCulture) + ",");
            output.AppendLine("    Rotation = " + model.Rotation.ToString("R", CultureInfo.InvariantCulture) + ",");
            output.AppendLine("    Scale = " + model.Scale.ToString("R", CultureInfo.InvariantCulture) + ",");
            output.AppendLine("    SourceYUp = " + (model.SourceYUp ? "true" : "false") + ",");
            output.AppendLine("    IsAvatar = " + (model.IsAvatar ? "true" : "false") + ",");
            output.AppendLine("    WalkAction = " + Literal(model.WalkAction) + ",");
            output.AppendLine("    ActionName = " + Literal(model.ActionName));
            output.AppendLine("});");
            if (model.PlayOnStart)
            {
                output.AppendLine(target + ".Models.PlayAction(" + id + ", " + Literal(model.ActionName) + ");");
            }
        }
        return output.ToString();
    }

    private static string Literal(string value)
    {
        var output = new StringBuilder("\"");
        foreach (char character in value)
        {
            if (character is '\\' or '"')
            {
                output.Append('\\');
                output.Append(character);
            }
            else if (char.IsControl(character))
            {
                output.Append("\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                output.Append(character);
            }
        }
        return output.Append('"').ToString();
    }
}
