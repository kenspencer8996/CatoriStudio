using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class SceneWorldDocument
{
    public static List<WorldModelInstance> ReadModels(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new();
        }
        using var document = JsonDocument.Parse(json);
        var entries = document.RootElement.TryGetProperty("SceneWorldModels", out var models)
            ? JsonSerializer.Deserialize(models.GetRawText(), ModelJsonContext.Default.ListWorldModelInstance) ?? new() : new();
        foreach (var model in entries)
        {
            AttachmentPointDocument.Validate(model.AttachmentPoints);
        }
        return entries;
    }

    public static string ReadPaths(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return "[]";
        }
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("SceneWorldPaths", out var paths) ? paths.GetRawText() : "[]";
    }

    public static string Write(string sceneJson, IEnumerable<WorldModelInstance> models, IEnumerable<WorldPathDefinition> paths)
    {
        var document = JsonNode.Parse(sceneJson) as JsonObject ?? throw new JsonException("A scene JSON object is required.");
        document["SceneWorldModels"] = JsonSerializer.SerializeToNode(models.ToList(), ModelJsonContext.Default.ListWorldModelInstance);
        document["SceneWorldPaths"] = JsonNode.Parse(WorldPathSerialization.Write(paths));
        return document.ToJsonString();
    }
}
