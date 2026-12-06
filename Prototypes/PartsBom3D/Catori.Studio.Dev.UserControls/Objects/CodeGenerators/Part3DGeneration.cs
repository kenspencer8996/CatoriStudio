using System.Globalization;
using System.Text;
using System.Text.Json;
using CatoriInterfaces.Parts;
using ModelDesignerSharpDX.Models;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class Part3DGeneration
{
    public static string Initializers(Part3DProgram program, string world)
    {
        Part3DDocuments.Validate(program);
        if (program.Recipes.Count == 0 && program.Assignments.Count == 0)
        {
            return "";
        }
        var output = new StringBuilder();
        output.AppendLine(world + ".Parts.Load(new CatoriInterfaces.Parts.Part3DProgram");
        output.AppendLine("{");
        output.AppendLine("    Recipes = new()");
        output.AppendLine("    {");
        foreach (var recipe in program.Recipes)
        {
            output.AppendLine("        new CatoriInterfaces.Parts.Part3DRecipe");
            output.AppendLine("        {");
            output.AppendLine("            PartKey = " + Id(recipe.PartKey) + ",");
            output.AppendLine("            CatalogPartId = " + recipe.CatalogPartId + ",");
            output.AppendLine("            Name = " + Literal(recipe.Name) + ",");
            output.AppendLine("            Unit = " + Literal(recipe.Unit) + ",");
            output.AppendLine("            IsMeasured = " + Bool(recipe.IsMeasured) + ",");
            output.AppendLine("            CostPerUnit = " + Decimal(recipe.CostPerUnit) + ",");
            if (recipe.Visual is { } visual)
            {
                output.AppendLine("            Visual = new CatoriInterfaces.Parts.Part3DVisual");
                output.AppendLine("            {");
                output.AppendLine("                ModelPath = " + Literal(visual.ModelPath) + ",");
                output.AppendLine("                SourceYUp = " + Bool(visual.SourceYUp) + ",");
                output.AppendLine("                LengthFeet = " + Number(visual.LengthFeet) + ",");
                output.AppendLine("                WidthFeet = " + Number(visual.WidthFeet) + ",");
                output.AppendLine("                HeightFeet = " + Number(visual.HeightFeet));
                output.AppendLine("            },");
            }
            output.AppendLine("            Requirements = new()");
            output.AppendLine("            {");
            foreach (var item in recipe.Requirements)
            {
                output.AppendLine("                new CatoriInterfaces.Parts.Part3DRequirement");
                output.AppendLine("                {");
                output.AppendLine("                    PartKey = " + Id(item.PartKey) + ",");
                output.AppendLine("                    Quantity = " + Decimal(item.Quantity) + ",");
                output.AppendLine("                    ScrapFactor = " + Decimal(item.ScrapFactor));
                output.AppendLine("                },");
            }
            output.AppendLine("            },");
            output.AppendLine("            Placements = new()");
            output.AppendLine("            {");
            foreach (var item in recipe.Placements)
            {
                output.AppendLine("                new CatoriInterfaces.Parts.Part3DPlacement");
                output.AppendLine("                {");
                output.AppendLine("                    OccurrenceId = " + Id(item.OccurrenceId) + ",");
                output.AppendLine("                    ChildPartKey = " + Id(item.ChildPartKey) + ",");
                output.AppendLine("                    Name = " + Literal(item.Name) + ",");
                output.AppendLine("                    X = " + Number(item.X) + ",");
                output.AppendLine("                    Y = " + Number(item.Y) + ",");
                output.AppendLine("                    Z = " + Number(item.Z) + ",");
                output.AppendLine("                    RotationX = " + Number(item.RotationX) + ",");
                output.AppendLine("                    RotationY = " + Number(item.RotationY) + ",");
                output.AppendLine("                    RotationZ = " + Number(item.RotationZ));
                output.AppendLine("                },");
            }
            output.AppendLine("            }");
            output.AppendLine("        },");
        }
        output.AppendLine("    },");
        output.AppendLine("    Assignments = new()");
        output.AppendLine("    {");
        foreach (var item in program.Assignments)
        {
            output.AppendLine("        new CatoriInterfaces.Parts.Part3DAssignment");
            output.AppendLine("        {");
            output.AppendLine("            ControlInstanceId = " + Id(item.ControlInstanceId) + ",");
            output.AppendLine("            OutputPartKey = " + Id(item.OutputPartKey) + ",");
            output.AppendLine("            SequenceId = " + Id(item.SequenceId) + ",");
            output.AppendLine("            Capacity = " + Decimal(item.Capacity) + ",");
            output.AppendLine("            OutputX = " + Number(item.OutputX) + ",");
            output.AppendLine("            OutputY = " + Number(item.OutputY) + ",");
            output.AppendLine("            OutputZ = " + Number(item.OutputZ) + ",");
            output.AppendLine("            ProcessOnSequenceCompleted = " + Bool(item.ProcessOnSequenceCompleted));
            output.AppendLine("        },");
        }
        output.AppendLine("    },");
        output.AppendLine("    Stock = new()");
        output.AppendLine("    {");
        foreach (var item in program.Stock)
        {
            output.AppendLine("        new CatoriInterfaces.Parts.Part3DStock");
            output.AppendLine("        {");
            output.AppendLine("            ControlInstanceId = " + Id(item.ControlInstanceId) + ",");
            output.AppendLine("            PartKey = " + Id(item.PartKey) + ",");
            output.AppendLine("            Quantity = " + Decimal(item.Quantity));
            output.AppendLine("        },");
        }
        output.AppendLine("    }");
        output.AppendLine("});");
        return output.ToString();
    }
    public static string ModelProperties(WorldModelInstance? model)
    {
        if (model is null)
        {
            return "";
        }
        var output = new StringBuilder();
        output.AppendLine("    PartKey = " + Id(model.PartKey) + ",");
        output.AppendLine("    PartRootInstanceId = " + Id(model.PartRootInstanceId) + ",");
        output.AppendLine("    PartInstanceKey = " + Id(model.PartInstanceKey) + ",");
        output.AppendLine("    ParentInstanceId = " + Id(model.ParentInstanceId) + ",");
        output.AppendLine("    AttachmentTransform = new double[] { " + string.Join(", ", model.AttachmentTransform.Select(Number)) + " },");
        return output.ToString();
    }
    private static string Id(Guid value)
    {
        return "new System.Guid(" + Literal(value.ToString()) + ")";
    }
    private static string Literal(string value)
    {
        return JsonSerializer.Serialize(value);
    }
    private static string Number(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentException("Part transforms must be finite.");
        }
        return value.ToString("R", CultureInfo.InvariantCulture);
    }
    private static string Decimal(decimal value)
    {
        return value.ToString(CultureInfo.InvariantCulture) + "m";
    }
    private static string Bool(bool value)
    {
        return value ? "true" : "false";
    }
}
