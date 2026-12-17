using System.Globalization;
using System.Text;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class AttachmentPointCodeGenerator
{
    public static string ModelProperties(IEnumerable<AttachmentPointDefinition> points)
    {
        var entries = points.ToList();
        AttachmentPointDocument.Validate(entries);
        var output = new StringBuilder();
        output.AppendLine("    AttachmentPoints = new ModelDesignerSharpDX.Models.AttachmentPointCollection");
        output.AppendLine("    {");
        foreach (var point in entries)
        {
            output.AppendLine("        new ModelDesignerSharpDX.Models.AttachmentPointDefinition");
            output.AppendLine("        {");
            output.AppendLine("            Id = new System.Guid(" + Literal(point.Id.ToString()) + "),");
            output.AppendLine("            Name = " + Literal(point.Name) + ",");
            output.AppendLine("            Description = " + Literal(point.Description) + ",");
            output.AppendLine("            Type = ModelDesignerSharpDX.Models.AttachmentPointType." + point.Type + ",");
            output.AppendLine("            CompatibilityCategory = " + (point.CompatibilityCategory is null ? "null" : Literal(point.CompatibilityCategory)) + ",");
            output.AppendLine("            X = " + Number(point.X) + ",");
            output.AppendLine("            Y = " + Number(point.Y) + ",");
            output.AppendLine("            Z = " + Number(point.Z) + ",");
            output.AppendLine("            RotationX = " + Number(point.RotationX) + ",");
            output.AppendLine("            RotationY = " + Number(point.RotationY) + ",");
            output.AppendLine("            RotationZ = " + Number(point.RotationZ));
            output.AppendLine("        },");
        }
        output.AppendLine("    },");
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
