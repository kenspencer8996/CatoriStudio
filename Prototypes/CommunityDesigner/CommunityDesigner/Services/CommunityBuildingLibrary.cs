using System.IO;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public sealed class CommunityBuildingLibrary
{
    public const string RandomType = "Totally random";
    public static string DefinitionDirectory => Path.Combine(CatoriInterfaces.CatoriDataPaths.StudioRoot, "Definitions", "Buildings");
    public static string FurnitureDirectory => Path.Combine(CatoriInterfaces.CatoriDataPaths.StudioRoot, "Models", "Furniture", "Modern");
    public List<CommunityBuildingChoice> Buildings { get; } = new();
    public List<string> Skipped { get; } = new();
    public static CommunityBuildingLibrary Read(string? directory = null)
    {
        directory ??= DefinitionDirectory;
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException("Building definitions folder not found: " + directory);
        }
        var library = new CommunityBuildingLibrary();
        foreach (string path in Directory.EnumerateFiles(directory, "*.json").Order())
        {
            try
            {
                var definition = BuildingDocument.Read(path);
                using var asset = ModelBackground.Load(BuildingDocument.Encode(definition), false);
                string type = string.IsNullOrWhiteSpace(definition.BuildingType) ? "Unspecified" : definition.BuildingType;
                string label = Path.GetFileNameWithoutExtension(path) + " — " + type + (definition.BuildingSubtype.Length == 0 ? "" : " / " + definition.BuildingSubtype);
                library.Buildings.Add(new CommunityBuildingChoice(path, label, type, definition, asset.Bounds));
            }
            catch (Exception error) when (error is ArgumentException or IOException or InvalidDataException or System.Text.Json.JsonException or FormatException or InvalidOperationException or NotSupportedException)
            {
                library.Skipped.Add(Path.GetFileName(path) + ": " + error.Message);
            }
        }
        if (library.Buildings.Count == 0)
        {
            throw new ArgumentException("No valid building definitions found in " + directory);
        }
        return library;
    }
    public IReadOnlyList<CommunityFurnitureAsset> ReadFurniture()
    {
        if (!Directory.Exists(FurnitureDirectory))
        {
            throw new DirectoryNotFoundException("Furniture folder not found: " + FurnitureDirectory);
        }
        var assets = new List<CommunityFurnitureAsset>();
        foreach (string path in Directory.EnumerateFiles(FurnitureDirectory).Where(p => new[] { ".obj", ".glb" }.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase) && !Path.GetFileName(p).Contains("Collection", StringComparison.OrdinalIgnoreCase)).Order())
        {
            try
            {
                using var asset = ModelBackground.Load(path, true);
                assets.Add(new CommunityFurnitureAsset(path, Path.GetFileNameWithoutExtension(path), asset.Bounds));
            }
            catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or InvalidOperationException)
            {
                Skipped.Add(Path.GetFileName(path) + ": " + error.Message);
            }
        }
        if (assets.Count == 0)
        {
            throw new ArgumentException("No usable OBJ/GLB furniture models were found in " + FurnitureDirectory);
        }
        return assets;
    }
}
