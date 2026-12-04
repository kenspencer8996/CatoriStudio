using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;

public static class ActionZoneDocument
{
    public static List<ActionZone> Read(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new();
        }
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object || !document.RootElement.TryGetProperty("ActionZones", out var data))
        {
            return new();
        }
        var zones = JsonSerializer.Deserialize(data.GetRawText(), ModelJsonContext.Default.ListActionZone) ?? throw new JsonException("Invalid ActionZones.");
        Validate(zones);
        return zones;
    }

    public static string Write(string json, IEnumerable<ActionZone> zones)
    {
        var entries = zones.ToList();
        Validate(entries);
        var node = JsonNode.Parse(json);
        var document = node as JsonObject ?? new JsonObject { ["Paths"] = node };
        if (entries.Count == 0 && node is JsonArray)
        {
            return json;
        }
        document["ActionZones"] = JsonSerializer.SerializeToNode(entries, ModelJsonContext.Default.ListActionZone);
        return document.ToJsonString();
    }

    public static HashSet<Guid> ReadAvatarIds(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("AvatarIds", out var ids)
            ? ids.EnumerateArray().Select(id => id.GetGuid()).ToHashSet() : new();
    }

    public static string WriteWorld(string paths, IEnumerable<ActionZone> zones, IEnumerable<Guid> avatars)
    {
        string data = Write(paths, zones);
        var ids = avatars.ToArray();
        if (ids.Length == 0)
        {
            return data;
        }
        var node = JsonNode.Parse(data);
        var document = node as JsonObject ?? new JsonObject { ["Paths"] = node };
        document["AvatarIds"] = JsonSerializer.SerializeToNode(ids);
        return document.ToJsonString();
    }

    public static void Validate(IReadOnlyList<ActionZone> zones)
    {
        if (zones.Any(zone => zone is null || zone.Id == Guid.Empty || Math.Abs(zone.X2 - zone.X1) < .01 || Math.Abs(zone.Y2 - zone.Y1) < .01)
            || zones.Select(zone => zone.Id).Distinct().Count() != zones.Count)
        {
            throw new ArgumentException("ActionZones need unique IDs and a nonzero floor area.");
        }
        foreach (var zone in zones)
        {
            if (zone.TargetView is not null)
            {
                ActionZoneCameraController.Validate(zone.TargetView);
            }
        }
    }
}
