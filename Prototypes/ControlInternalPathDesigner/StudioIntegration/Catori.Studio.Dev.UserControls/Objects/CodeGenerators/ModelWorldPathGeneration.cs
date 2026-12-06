using System.Globalization;
using System.Text;
using Catori.Studio.Dev.Data.Entities;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Services;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class ModelWorldPathGeneration
{
    public static string Initializers(ViewEntity view)
    {
        var paths = WorldPathSerialization.Read(view.WorldPathsJson);
        var output = new StringBuilder();
        foreach (var path in paths)
        {
            var target = view.WorldModels.SingleOrDefault(model => model.InstanceId == path.TargetInstanceId);
            if (target is null && !((path.StreetInstanceId is not null || path.OwnerInstanceId is not null) && path.TargetInstanceId == Guid.Empty))
            {
                throw new InvalidOperationException("Assign an existing world model to path '" + path.Name + "' before generation.");
            }
            if (path.Points.Count < 2 || path.Points.Zip(path.Points.Skip(1)).Any(pair => (pair.First.Position - pair.Second.Position).Length <= 0))
            {
                throw new InvalidOperationException("Path '" + path.Name + "' requires at least two distinct consecutive points.");
            }
            if (path.Keyframes.Count > 0)
            {
                foreach (var frame in path.Keyframes)
                {
                    var actionModel = frame.TargetInstanceId == Guid.Empty ? target ?? throw new InvalidOperationException("Assign an action target before generation.") : view.WorldModels.Single(model => model.InstanceId == frame.TargetInstanceId);
                    _ = CatoriInterfaces.KeyframeCommands.Read(frame.Json);
                }
            }
            output.AppendLine("_view.World3D.Paths.Items.Add(new ModelDesignerSharpDX.Models.WorldPathDefinition");
            output.AppendLine("{");
            output.AppendLine("    PathId = new System.Guid(" + Literal(path.PathId.ToString()) + "),");
            if (path.OwnerInstanceId is Guid ownerId)
            {
                output.AppendLine("    OwnerInstanceId = new System.Guid(" + Literal(ownerId.ToString()) + "),");
            }
            if (path.StreetInstanceId is Guid streetId)
            {
                output.AppendLine("    StreetInstanceId = new System.Guid(" + Literal(streetId.ToString()) + "),");
                output.AppendLine("    StreetPathKey = " + Literal(path.StreetPathKey) + ",");
                output.AppendLine("    StreetGeneratedFingerprint = " + Literal(path.StreetGeneratedFingerprint) + ",");
            }
            output.AppendLine("    Name = " + Literal(path.Name) + ",");
            output.AppendLine("    AutoNameFromControl = " + (path.AutoNameFromControl ? "true" : "false") + ",");
            output.AppendLine("    Color = " + Literal(path.Color) + ",");
            output.AppendLine("    TargetInstanceId = new System.Guid(" + Literal(path.TargetInstanceId.ToString()) + "),");
            output.AppendLine("    Seconds = " + Number(path.Seconds) + ",");
            output.AppendLine("    AlignToPath = " + (path.AlignToPath ? "true" : "false") + ",");
            output.Append(ControlInternalPathCodeGenerator.PathProperties(path));
            output.AppendLine("    Points = new()");
            output.AppendLine("    {");
            foreach (var point in path.Points)
            {
                output.AppendLine("        new ModelDesignerSharpDX.Models.WorldPathPoint");
                output.AppendLine("        {");
                output.AppendLine("            X = " + Number(point.X) + ",");
                output.AppendLine("            Y = " + Number(point.Y) + ",");
                output.AppendLine("            Z = " + Number(point.Z));
                output.AppendLine("        },");
            }
            output.AppendLine("    },");
            output.AppendLine("    Keyframes = new()");
            output.AppendLine("    {");
            foreach (var frame in path.Keyframes)
            {
                output.AppendLine("        new ModelDesignerSharpDX.Models.WorldPathKeyframe");
                output.AppendLine("        {");
                if (frame.AutomaticOwnerInstanceId is Guid automaticOwner)
                {
                    output.AppendLine("            AutomaticOwnerInstanceId = new System.Guid(" + Literal(automaticOwner.ToString()) + "),");
                }
                output.AppendLine("            PositionPercent = " + Number(frame.PositionPercent) + ",");
                output.AppendLine("            Action = " + Literal(frame.Action) + ",");
                output.AppendLine("            ParametersJson = " + Literal(frame.ParametersJson) + ",");
                output.AppendLine("            TargetInstanceId = new System.Guid(" + Literal(frame.TargetInstanceId.ToString()) + "),");
                output.AppendLine("            Angle = " + Number(frame.Angle) + ",");
                output.AppendLine("            Duration = " + Number(frame.Duration));
                output.AppendLine("        },");
            }
            output.AppendLine("    }");
            output.AppendLine("});");
        }
        if (paths.Count > 0)
        {
            output.AppendLine(KeyframeBinding("_view.World3D"));
        }
        return output.ToString();
    }
    public static string KeyframeBinding(string worldExpression)
    {
        return """
                _view.World3D.Playback.KeyframeRunnerFactory = path =>
                {
                    var runner = new CatoriShared.AnimationHelpers.PathKeyframeRunner(path.Keyframes.Select(frame =>
                        new CatoriShared.AnimationHelpers.PathKeyframeTrigger(frame.PositionPercent, _ =>
                        {
                            _view.World3D.ExecuteKeyframeAction(frame.TargetInstanceId == System.Guid.Empty ? path.TargetInstanceId : frame.TargetInstanceId, frame.Json);
                            return System.Threading.Tasks.Task.CompletedTask;
                        })));
                    return percent => runner.Advance(percent, 0, false, _view.World3D);
                };
                """.Replace("_view.World3D", worldExpression, StringComparison.Ordinal);
    }
    private static string Number(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("Path values must be finite.");
        }
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
    private static string Literal(string value)
    {
        return System.Text.Json.JsonSerializer.Serialize(value);
    }
}
