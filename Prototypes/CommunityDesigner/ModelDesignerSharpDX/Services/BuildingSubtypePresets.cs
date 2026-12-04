using System.IO;
using System.Text.Json;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class BuildingSubtypePresets
{
    public static bool Apply(BuildingDefinition definition)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(BuildingTypeCatalog.DefaultPath));
        if (!document.RootElement.TryGetProperty("_presets", out var presets))
        {
            return false;
        }
        var match = presets.EnumerateObject().FirstOrDefault(item => item.Name.Equals(definition.BuildingSubtype, StringComparison.OrdinalIgnoreCase));
        if (match.Value.ValueKind != JsonValueKind.Object)
        {
            return false;
        }
        var data = match.Value;
        double Number(string name, double fallback) => data.TryGetProperty(name, out var value) ? value.GetDouble() : fallback;
        string Text(string name, string fallback) => data.TryGetProperty(name, out var value) ? value.GetString() ?? fallback : fallback;
        var preset = new BuildingDefinition { Width = Number("Width", 40), Depth = Number("Depth", 30), Height = Number("Height", 10) };
        preset.Roof.Type = Enum.Parse<BuildingRoofType>(Text("Roof", "Gable"));
        preset.Roof.PeakDirection = Enum.Parse<BuildingPeakDirection>(Text("Direction", "X"));
        preset.Roof.PeakHeight = Number("Peak", 6);
        preset.Doors.Clear();
        foreach (var position in data.GetProperty("Doors").EnumerateArray())
        {
            preset.Doors.Add(new BuildingDoorDefinition { Position = position.GetDouble(), Width = Number("DoorWidth", 3), Height = Number("DoorHeight", 7), Type = Enum.Parse<BuildingDoorType>(Text("DoorType", "Single")) });
        }
        preset.Windows.Clear();
        foreach (var row in data.GetProperty("Rows").EnumerateArray())
        {
            foreach (var position in row.GetProperty("Positions").EnumerateArray())
            {
                preset.Windows.Add(new BuildingWindowDefinition { Position = position.GetDouble(), HeightAboveGround = row.GetProperty("Bottom").GetDouble(), Width = Number("WindowWidth", 4), Height = Number("WindowHeight", 3), Type = Enum.Parse<BuildingWindowType>(Text("WindowType", "Single")) });
            }
        }
        BuildingValidation.Validate(preset);
        definition.Width = preset.Width;
        definition.Depth = preset.Depth;
        definition.Height = preset.Height;
        definition.WallThickness = preset.WallThickness;
        definition.FoundationHeight = preset.FoundationHeight;
        definition.Roof.Type = preset.Roof.Type;
        definition.Roof.PeakDirection = preset.Roof.PeakDirection;
        definition.Roof.PeakHeight = preset.Roof.PeakHeight;
        definition.Porch.Type = BuildingPorchType.None;
        definition.Doors.Clear();
        foreach (var door in preset.Doors)
        {
            definition.Doors.Add(door);
        }
        definition.Windows.Clear();
        foreach (var window in preset.Windows)
        {
            definition.Windows.Add(window);
        }
        return true;
    }
}
