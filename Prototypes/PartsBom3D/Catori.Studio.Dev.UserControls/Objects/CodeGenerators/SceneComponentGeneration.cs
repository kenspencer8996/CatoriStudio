using System.Globalization;
using System.IO;
using System.Text;
using Catori.Studio.Dev.Data.Entities;
using ModelDesignerSharpDX.Services;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class SceneComponentGeneration
{
    public static string Initializers(ViewSceneEntity scene, string canvasName)
    {
        var output = new StringBuilder();
        foreach (var data in SceneComponentDocument.Read(scene.Scene3DJson))
        {
            if (!string.IsNullOrWhiteSpace(data.ModelPath))
            {
                ModelBackground.ValidatePath(data.ModelPath);
            }
            output.AppendLine("_view." + canvasName + "UserControl.Components.Add(new ModelDesignerSharpDX.Models.SceneComponentDefinition");
            output.AppendLine("{");
            output.AppendLine("    Id = new System.Guid(" + Literal(data.Id.ToString()) + "),");
            output.AppendLine("    Kind = ModelDesignerSharpDX.Models.SceneComponentKind." + data.Kind + ",");
            output.AppendLine("    Name = " + Literal(data.Name) + ",");
            output.AppendLine("    Variant = " + Literal(data.Variant) + ",");
            output.AppendLine("    ModelPath = " + Literal(string.IsNullOrWhiteSpace(data.ModelPath) ? "" : Path.GetFullPath(data.ModelPath)) + ",");
            output.AppendLine("    SourceYUp = " + (data.SourceYUp ? "true" : "false") + ",");
            output.AppendLine("    Width = " + Number(data.Width) + ",");
            output.AppendLine("    Depth = " + Number(data.Depth) + ",");
            output.AppendLine("    Height = " + Number(data.Height) + ",");
            output.AppendLine("    X = " + Number(data.X) + ",");
            output.AppendLine("    Y = " + Number(data.Y) + ",");
            output.AppendLine("    Z = " + Number(data.Z) + ",");
            output.AppendLine("    Rotation = " + Number(data.Rotation) + ",");
            output.AppendLine("    Scale = " + Number(data.Scale) + ",");
            output.AppendLine("    Destination = " + Literal(data.Destination) + ",");
            output.AppendLine("    Cost = " + data.Cost.ToString(CultureInfo.InvariantCulture) + "m,");
            output.AppendLine("    Levels = " + data.Levels + ",");
            output.AppendLine("    Level = " + data.Level + ",");
            output.AppendLine("    ParentId = " + (data.ParentId is Guid parent ? "new System.Guid(" + Literal(parent.ToString()) + ")" : "null"));
            output.AppendLine("});");
        }
        return output.ToString();
    }
    private static string Number(double value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
    private static string Literal(string value)
    {
        var result = new StringBuilder("\"");
        foreach (char character in value)
        {
            if (character is '\\' or '"')
            {
                result.Append('\\');
                result.Append(character);
            }
            else if (char.IsControl(character))
            {
                result.Append("\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture));
            }
            else
            {
                result.Append(character);
            }
        }
        return result.Append('"').ToString();
    }
}
