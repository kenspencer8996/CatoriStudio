using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityDocument
{
    public const string MetadataKey = "CommunityDesigner";
    private const string LegacyMetadataKey = "StreetNetworkDesigner";
    public static string Write(string scene, IEnumerable<CommunityConnection> connections, bool snappingEnabled, string name = "Community")
    {
        var document = JsonNode.Parse(scene)!.AsObject();
        var links = new JsonArray();
        foreach (var connection in connections)
        {
            links.Add(new JsonObject
            {
                ["Id"] = connection.Id.ToString(),
                ["FromInstanceId"] = connection.FromInstanceId.ToString(),
                ["FromStreetId"] = connection.FromStreetId.ToString(),
                ["FromEnd"] = connection.FromEnd,
                ["ToInstanceId"] = connection.ToInstanceId.ToString(),
                ["ToStreetId"] = connection.ToStreetId.ToString(),
                ["ToEnd"] = connection.ToEnd
            });
        }
        document.Remove(LegacyMetadataKey);
        document[MetadataKey] = new JsonObject { ["Name"] = name, ["SchemaVersion"] = 1, ["SnappingEnabled"] = snappingEnabled, ["Connections"] = links };
        return document.ToJsonString();
    }
    public static CommunityMetadata Read(string scene)
    {
        using var json = JsonDocument.Parse(scene);
        var metadata = new CommunityMetadata();
        if (json.RootElement.TryGetProperty(MetadataKey, out var value) || json.RootElement.TryGetProperty(LegacyMetadataKey, out value))
        {
            metadata.Name = value.TryGetProperty("Name", out var name) ? name.GetString() ?? "Community" : "Community";
            metadata.SchemaVersion = value.GetProperty("SchemaVersion").GetInt32();
            metadata.SnappingEnabled = value.GetProperty("SnappingEnabled").GetBoolean();
            foreach (var link in value.GetProperty("Connections").EnumerateArray())
            {
                metadata.Connections.Add(new CommunityConnection
                {
                    Id = link.GetProperty("Id").GetGuid(),
                    FromInstanceId = link.GetProperty("FromInstanceId").GetGuid(),
                    FromStreetId = link.GetProperty("FromStreetId").GetGuid(),
                    FromEnd = link.GetProperty("FromEnd").GetBoolean(),
                    ToInstanceId = link.GetProperty("ToInstanceId").GetGuid(),
                    ToStreetId = link.GetProperty("ToStreetId").GetGuid(),
                    ToEnd = link.GetProperty("ToEnd").GetBoolean()
                });
            }
        }
        if (metadata.SchemaVersion != 1 || metadata.Connections is null || metadata.Connections.Any(c => c is null || c.Id == Guid.Empty || c.FromInstanceId == c.ToInstanceId) || metadata.Connections.Select(c => c.Id).Distinct().Count() != metadata.Connections.Count)
        {
            throw new InvalidDataException("Unsupported or invalid community metadata.");
        }
        var models = SceneWorldDocument.ReadModels(scene).ToDictionary(m => m.InstanceId);
        var used = new HashSet<(Guid, Guid, bool)>();
        foreach (var link in metadata.Connections)
        {
            foreach (var end in new[] { (link.FromInstanceId, link.FromStreetId, link.FromEnd), (link.ToInstanceId, link.ToStreetId, link.ToEnd) })
            {
                if (!used.Add(end) || !models.TryGetValue(end.Item1, out var model) || !StreetDocument.IsStreet(model.ModelPath) || !StreetDocument.Read(model.ModelPath).Streets.Any(s => s.Id == end.Item2))
                {
                    throw new InvalidDataException("A connection has a missing component, missing street, or occupied endpoint.");
                }
            }
        }
        return metadata;
    }
    public static void Save(string path, string json)
    {
        _ = Read(json);
        string full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full + ".tmp", json);
        File.Move(full + ".tmp", full, true);
    }
    public static string Import(string path)
    {
        string json = File.ReadAllText(path);
        if (WorldSceneState.IsSceneDocument(json))
        {
            _ = Read(json);
            return json;
        }
        var block = StreetDocument.Read(path);
        var model = new WorldModelInstance { Name = block.Name, ModelPath = StreetDocument.Encode(block), SourceYUp = false };
        var paths = StreetPathGeneration.Generate(block, model.InstanceId, System.Windows.Media.Media3D.Transform3D.Identity);
        return SceneWorldDocument.Write("{}", new[] { model }, paths);
    }
}
