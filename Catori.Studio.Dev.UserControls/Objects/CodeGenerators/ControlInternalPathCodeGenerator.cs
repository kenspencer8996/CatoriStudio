using System.Globalization;
using System.Text;
using System.Text.Json;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class ControlInternalPathCodeGenerator
{
    public static string PathProperties(WorldPathDefinition path)
    {
        var output = new StringBuilder();
        if (path.ActionTargetInstanceId != Guid.Empty)
        {
            output.AppendLine("    ActionTargetInstanceId = " + Id(path.ActionTargetInstanceId) + ",");
        }
        Connection(output, "StartConnection", path.StartConnection);
        Connection(output, "EndConnection", path.EndConnection);
        if (path.InternalTraversal is { } link)
        {
            output.AppendLine("    InternalTraversal = new ModelDesignerSharpDX.InternalPaths.ControlInternalPathTraversal");
            output.AppendLine("    {");
            output.AppendLine("        ControlInstanceId = " + Id(link.ControlInstanceId) + ",");
            output.AppendLine("        SequenceId = " + Id(link.SequenceId) + ",");
            output.AppendLine("        ResumePathId = " + Id(link.ResumePathId) + ",");
            output.AppendLine("        DefinitionJson = " + Literal(link.DefinitionJson) + ",");
            output.AppendLine("        InheritedKeyframes = new()");
            output.AppendLine("        {");
            foreach (var frame in link.InheritedKeyframes)
            {
                output.AppendLine("            new ModelDesignerSharpDX.Models.WorldPathKeyframe");
                output.AppendLine("            {");
                if (frame.StartPathId is Guid startPathId)
                {
                    output.AppendLine("                StartPathId = " + Id(startPathId) + ",");
                }
                output.AppendLine("                TargetInstanceId = " + Id(frame.TargetInstanceId) + ",");
                output.AppendLine("                PositionPercent = " + Number(frame.PositionPercent) + ",");
                output.AppendLine("                Action = " + Literal(frame.Action) + ",");
                output.AppendLine("                Angle = " + Number(frame.Angle) + ",");
                output.AppendLine("                Duration = " + Number(frame.Duration) + ",");
                output.AppendLine("                ParametersJson = " + Literal(frame.ParametersJson));
                output.AppendLine("            },");
            }
            output.AppendLine("        }");
            output.AppendLine("    },");
        }
        return output.ToString();
    }
    private static void Connection(StringBuilder output, string property, WorldPathControlConnection? connection)
    {
        if (connection is null)
        {
            return;
        }
        output.AppendLine("    " + property + " = new ModelDesignerSharpDX.InternalPaths.WorldPathControlConnection");
        output.AppendLine("    {");
        output.AppendLine("        ControlInstanceId = " + Id(connection.ControlInstanceId) + ",");
        output.AppendLine("        SequenceId = " + Id(connection.SequenceId) + ",");
        output.AppendLine("        IsEntrance = " + (connection.IsEntrance ? "true" : "false") + ",");
        output.AppendLine("        DefinitionJson = " + Literal(connection.DefinitionJson));
        output.AppendLine("    },");
    }
    private static string Id(Guid value)
    {
        return "new System.Guid(" + Literal(value.ToString()) + ")";
    }
    private static string Number(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("Keyframe values must be finite.");
        }
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
    private static string Literal(string value)
    {
        return JsonSerializer.Serialize(value);
    }
}
