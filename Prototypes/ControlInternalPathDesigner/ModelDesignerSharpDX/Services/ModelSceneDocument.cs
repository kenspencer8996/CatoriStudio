using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class ModelSceneDocument
{
    public static List<ModelPlacement> ReadModels(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<ModelPlacement>();
        }
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("AnimatedModels", out var models)
            ? JsonSerializer.Deserialize(models.GetRawText(), ModelJsonContext.Default.ListModelPlacement) ?? throw new JsonException("Invalid animated models.")
            : new List<ModelPlacement>();
    }

    public static string WriteModels(string roomJson, IEnumerable<ModelPlacement> models)
    {
        var document = JsonNode.Parse(roomJson) as JsonObject ?? throw new JsonException("A room JSON object is required.");
        document["AnimatedModels"] = JsonSerializer.SerializeToNode(models.ToList(), ModelJsonContext.Default.ListModelPlacement);
        return document.ToJsonString();
    }

    public static string RoomOnly(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return "";
        }
        var document = JsonNode.Parse(json) as JsonObject ?? throw new JsonException("A room JSON object is required.");
        document.Remove("AnimatedModels");
        document.Remove("Components");
        return document.ToJsonString();
    }
}
