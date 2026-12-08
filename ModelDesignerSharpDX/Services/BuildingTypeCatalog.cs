using System.IO;
using System.Text.Json;
namespace ModelDesignerSharpDX.Services;
/// <summary>Authoring classifications come from an editable JSON file, never enums.</summary>
public sealed class BuildingTypeCatalog
{
    private readonly Dictionary<string, IReadOnlyList<string>> subtypes;
    public IReadOnlyList<string> Types => subtypes.Keys.ToArray();
    public static string DefaultPath => Path.Combine(Path.GetDirectoryName(typeof(BuildingTypeCatalog).Assembly.Location)!, "BuildingCatalog", "BuildingTypes.json");
    private BuildingTypeCatalog(Dictionary<string, IReadOnlyList<string>> subtypes)
    {
        this.subtypes = subtypes;
    }
    public static BuildingTypeCatalog Read(string? path = null)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path ?? DefaultPath));
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("BuildingTypes.json must contain building types with subtype arrays.");
        }
        var entries = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in document.RootElement.EnumerateObject())
        {
            if (entry.Name == "_presets")
            {
                continue;
            }
            if (string.IsNullOrWhiteSpace(entry.Name) || entry.Value.ValueKind != JsonValueKind.Array || entries.ContainsKey(entry.Name))
            {
                throw new InvalidDataException("BuildingTypes.json needs unique nonempty type names and subtype arrays.");
            }
            var values = new List<string>();
            foreach (var value in entry.Value.EnumerateArray())
            {
                if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                {
                    throw new InvalidDataException("Every building subtype must be a nonempty string.");
                }
                string name = value.GetString()!;
                if (values.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("A building type cannot contain duplicate subtypes.");
                }
                values.Add(name);
            }
            entries.Add(entry.Name, values.AsReadOnly());
        }
        if (entries.Count == 0)
        {
            throw new InvalidDataException("BuildingTypes.json must contain at least one building type.");
        }
        return new BuildingTypeCatalog(entries);
    }
    public IReadOnlyList<string> GetSubtypes(string type)
    {
        return subtypes.GetValueOrDefault(type) ?? Array.Empty<string>();
    }
}
