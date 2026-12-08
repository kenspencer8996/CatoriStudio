using System.IO;
using System.Text;
using System.Text.Json;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class StreetDocument
{
    public const string Prefix = "street:";
    public static bool IsStreet(string? path)
    {
        return path is not null && (path.StartsWith(Prefix, StringComparison.Ordinal) || path.EndsWith(".street.json", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".streetblock.json", StringComparison.OrdinalIgnoreCase));
    }
    public static StreetBlockDefinition Read(string path)
    {
        string json = path.StartsWith(Prefix, StringComparison.Ordinal) ? Encoding.UTF8.GetString(Convert.FromBase64String(path[Prefix.Length..])) : File.ReadAllText(path);
        if (WorldSceneState.IsSceneDocument(json)) throw new InvalidDataException("This file contains a complete community. Use Add a saved street, street block or complete community to import all its objects and paths.");
        var result = JsonSerializer.Deserialize(json, ModelJsonContext.Default.StreetBlockDefinition) ?? throw new InvalidDataException("The street definition is empty.");
        if (result.SchemaVersion == 1 && result.Streets is not null)
        {
            foreach (var street in result.Streets.Where(s => s?.Centerline?.Points is not null))
            {
                foreach (var point in street.Centerline.Points.Where(p => p is not null))
                {
                    point.Z += street.Elevation;
                }
            }
            result.SchemaVersion = 2;
        }
        StreetValidation.Validate(result);
        return result;
    }
    public static string Encode(StreetBlockDefinition block)
    {
        StreetValidation.Validate(block);
        return Prefix + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(block, ModelJsonContext.Default.StreetBlockDefinition)));
    }
    public static StreetBlockDefinition Clone(StreetBlockDefinition block, bool newIdentity = false)
    {
        var copy = Read(Encode(block));
        if (newIdentity)
        {
            copy.Id = Guid.NewGuid();
            copy.Name += " copy";
            copy.SourcePath = "";
            var ids = new Dictionary<Guid, Guid>();
            foreach (var street in copy.Streets)
            {
                ids[street.Id] = Guid.NewGuid();
                street.Id = ids[street.Id];
                street.Centerline.PathId = Guid.NewGuid();
            }
            foreach (var link in copy.Connections)
            {
                link.Id = Guid.NewGuid();
                link.FromStreetId = ids[link.FromStreetId];
                link.ToStreetId = ids.GetValueOrDefault(link.ToStreetId);
                link.Link.PathId = Guid.NewGuid();
            }
        }
        return copy;
    }
    public static void Save(string path, StreetBlockDefinition block)
    {
        StreetValidation.Validate(block);
        string full = Path.GetFullPath(path);
        block.SourcePath = full;
        string json = JsonSerializer.Serialize(block, ModelJsonContext.Default.StreetBlockDefinition);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full + ".tmp", json);
        File.Move(full + ".tmp", full, true);
        block.SourcePath = full;
    }
}
