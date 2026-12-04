using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class SceneComponentDocument
{
    public static List<SceneComponentDefinition> Read(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new();
        }
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("Components", out var data)
            ? JsonSerializer.Deserialize(data.GetRawText(), ModelJsonContext.Default.ListSceneComponentDefinition) ?? throw new JsonException("Invalid scene components.")
            : new();
    }
    public static string Write(string json, IEnumerable<SceneComponentDefinition> components)
    {
        var document = JsonNode.Parse(json) as JsonObject ?? throw new JsonException("A scene object is required.");
        document["Components"] = JsonSerializer.SerializeToNode(components.ToList(), ModelJsonContext.Default.ListSceneComponentDefinition);
        return document.ToJsonString();
    }
}
