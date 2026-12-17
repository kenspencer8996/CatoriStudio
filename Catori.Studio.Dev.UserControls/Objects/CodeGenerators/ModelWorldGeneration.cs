using System.Globalization;
using System.IO;
using System.Text;
using System.Security;
using System.Text.RegularExpressions;
using Catori.Studio.Dev.Data.Entities;
using ModelDesignerSharpDX.Services;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class ModelWorldGeneration
{
    public static string PrepareViewTemplate(string template, ViewEntity view)
    {
        if (view.WorldType != ViewWorldType.ThreeDimensional)
        {
            return template;
        }
        if (!template.Contains("{{worldxaml}}", StringComparison.Ordinal))
        {
            var canvas = new Regex("(<Canvas\\b[^>]*x:Name=\"MainCanvas\"[^>]*>)");
            if (!canvas.IsMatch(template))
            {
                throw new InvalidOperationException("A 3D View template requires the existing MainCanvas world host.");
            }
            template = canvas.Replace(template, "$1" + Environment.NewLine + "{{worldxaml}}", 1);
        }
        return Regex.Replace(template, "(<Window\\b[^>]*\\bTitle=\")[^\"]*(\")",
            match => match.Groups[1].Value + SecurityElement.Escape(view.ViewName) + match.Groups[2].Value);
    }
    public static string Background(ViewEntity view)
    {
        return view.WorldType == ViewWorldType.ThreeDimensional
            ? CodeGeneratorBase.GetTemplateFor("ViewWorldBackground").TemplateContent : "";
    }
    public static string Initializers(ViewEntity view)
    {
        if (view.WorldType != ViewWorldType.ThreeDimensional)
        {
            return "";
        }
        var output = new StringBuilder();
        var attachmentDefinitions = AttachmentPointSceneDocument.Read(view.WorldPathsJson);
        if (view.WorldModels.Any(model => model.InstanceId == Guid.Empty || model.ViewId != view.ViewId)
            || view.WorldModels.Select(model => model.InstanceId).Distinct().Count() != view.WorldModels.Count)
        {
            throw new InvalidOperationException("World models require unique instance IDs owned by this View.");
        }
        var internalDefinitions = ModelDesignerSharpDX.InternalPaths.ControlInternalPathSceneDocument.Read(view.WorldPathsJson);
        var partProgram = ModelDesignerSharpDX.Parts.Part3DSceneDocument.Read(view.WorldPathsJson);
        output.Append(InternalPathDefaultGeneration.Initializers(view.WorldModels.Select(model => model.ModelPath).Concat(partProgram.Recipes.Where(recipe => recipe.Visual is not null).Select(recipe => recipe.Visual!.ModelPath))));
        var partModels = ModelDesignerSharpDX.Parts.Part3DSceneDocument.ReadInstances(view.WorldPathsJson).ToDictionary(model => model.InstanceId);
        foreach (var data in view.WorldModels)
        {
            bool airliner = WorldModelActionCatalog.IsNativeAsset(data.ModelPath);
            if (!airliner)
            {
                ModelBackground.ValidatePath(data.ModelPath);
            }
            output.AppendLine("_view.World3D.Models.Add(new ModelDesignerSharpDX.Models.WorldModelInstance");
            output.AppendLine("{");
            output.AppendLine("    InstanceId = new System.Guid(" + Literal(data.InstanceId.ToString()) + "),");
            output.Append(Part3DGeneration.ModelProperties(partModels.GetValueOrDefault(data.InstanceId)));
            output.Append(AttachmentPointCodeGenerator.ModelProperties(attachmentDefinitions.GetValueOrDefault(data.InstanceId) ?? new ModelDesignerSharpDX.Models.AttachmentPointCollection()));
            output.AppendLine("    IsAvatar = " + (ActionZoneDocument.ReadAvatarIds(view.WorldPathsJson).Contains(data.InstanceId) ? "true" : "false") + ",");
            output.AppendLine("    Name = " + Literal(data.Name) + ",");
            output.AppendLine("    ModelPath = " + Literal(StreetDocument.IsStreet(data.ModelPath) ? StreetDocument.Encode(StreetDocument.Read(data.ModelPath)) : IndustrialLotDocument.IsLot(data.ModelPath) ? IndustrialLotDocument.Encode(IndustrialLotDocument.Read(data.ModelPath)) : BuildingDocument.IsBuilding(data.ModelPath) ? BuildingDocument.Encode(BuildingDocument.Read(data.ModelPath)) : airliner ? data.ModelPath : Path.GetFullPath(data.ModelPath)) + ",");
            if (internalDefinitions.TryGetValue(data.InstanceId, out string? internalDefinition))
            {
                output.AppendLine("    InternalPathDefinitionJson = " + Literal(internalDefinition) + ",");
            }
            output.AppendLine("    SourceYUp = " + (data.SourceYUp ? "true" : "false") + ",");
            output.AppendLine("    X = " + Number(data.X) + ",");
            output.AppendLine("    Y = " + Number(data.Y) + ",");
            output.AppendLine("    Z = " + Number(data.Z) + ",");
            output.AppendLine("    RotationX = " + Number(data.RotationX) + ",");
            output.AppendLine("    RotationY = " + Number(data.RotationY) + ",");
            output.AppendLine("    RotationZ = " + Number(data.RotationZ) + ",");
            output.AppendLine("    ScaleX = " + Number(data.ScaleX) + ",");
            output.AppendLine("    ScaleY = " + Number(data.ScaleY) + ",");
            output.AppendLine("    ScaleZ = " + Number(data.ScaleZ) + ",");
            output.AppendLine("    IsVisible = " + (data.IsVisible ? "true" : "false"));
            output.AppendLine("}, false);");
        }
        output.Append(ModelWorldPathGeneration.Initializers(view));
        output.Append(Part3DGeneration.Initializers(ModelDesignerSharpDX.Parts.Part3DSceneDocument.Read(view.WorldPathsJson), "_view.World3D"));
        if (ActionZoneDocument.Read(view.WorldPathsJson).Count > 0)
        {
            output.AppendLine("_view.World3D.ActionZones.Load(ModelDesignerSharpDX.Services.ActionZoneDocument.Read(" + Literal(view.WorldPathsJson) + "));");
        }
        return output.ToString();
    }
    private static string Number(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("World transforms must be finite.");
        }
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
