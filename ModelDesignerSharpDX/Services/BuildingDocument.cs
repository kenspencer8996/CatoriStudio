using System.IO;
using System.Text;
using System.Text.Json;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class BuildingDocument
{
    public const string Prefix = "building:";
    public static bool IsBuilding(string? path)
    {
        return path is not null && !StreetDocument.IsStreet(path) && (path.StartsWith(Prefix, StringComparison.Ordinal) || path.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
    }
    public static BuildingDefinition Read(string path)
    {
        string json = path.StartsWith(Prefix, StringComparison.Ordinal)
            ? Encoding.UTF8.GetString(Convert.FromBase64String(path[Prefix.Length..])) : File.ReadAllText(path);
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !new[] { "Width", "Depth", "Height" }.All(name => document.RootElement.EnumerateObject().Any(property => property.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.Number)))
        {
            throw new InvalidDataException("Choose a building definition JSON file created by Building Builder.");
        }
        var definition = JsonSerializer.Deserialize(json, ModelJsonContext.Default.BuildingDefinition) ?? throw new InvalidDataException("The building definition is empty.");
        BuildingValidation.Validate(definition);
        return definition;
    }
    public static string Encode(BuildingDefinition definition)
    {
        PrepareTextures(definition);
        BuildingValidation.Validate(definition);
        return Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(definition, ModelJsonContext.Default.BuildingDefinition)));
    }
    public static BuildingDefinition Clone(BuildingDefinition definition, bool newIdentity = false)
    {
        var copy = Read(Encode(definition));
        if (newIdentity)
        {
            copy.Id = Guid.NewGuid();
            copy.Name += " copy";
            copy.SourcePath = "";
            copy.Roof.Id = Guid.NewGuid();
            copy.Porch.Id = Guid.NewGuid();
            foreach (var wall in new[] { copy.Front, copy.Rear, copy.Left, copy.Right })
            {
                wall.Id = Guid.NewGuid();
            }
            foreach (var door in copy.Doors)
            {
                door.Id = Guid.NewGuid();
            }
            foreach (var window in copy.Windows)
            {
                window.Id = Guid.NewGuid();
            }
        }
        return copy;
    }
    private static void PrepareTextures(BuildingDefinition definition)
    {
        foreach (var wall in new[] { definition.Front, definition.Rear, definition.Left, definition.Right })
        {
            if (wall is not null && string.IsNullOrWhiteSpace(wall.TextureData) && !string.IsNullOrWhiteSpace(wall.TexturePath) && File.Exists(wall.TexturePath))
            {
                var bytes = File.ReadAllBytes(wall.TexturePath);
                if (bytes.Length > 16 * 1024 * 1024)
                {
                    throw new ArgumentException("Choose a wall texture smaller than 16 MB.");
                }
                wall.TextureData = Convert.ToBase64String(bytes);
            }
        }
    }
    public static void Save(string path, BuildingDefinition definition)
    {
        PrepareTextures(definition);
        BuildingValidation.Validate(definition);
        string full = Path.GetFullPath(path);
        definition.SourcePath = full;
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        string temporary = full + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(definition, ModelJsonContext.Default.BuildingDefinition));
        File.Move(temporary, full, true);
    }
}
