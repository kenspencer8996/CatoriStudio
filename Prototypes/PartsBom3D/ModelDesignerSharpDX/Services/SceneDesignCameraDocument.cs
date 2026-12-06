using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class SceneDesignCameraDocument
{
    public static ActionZoneCamera? Read(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("DesignCamera", out var camera))
        {
            return null;
        }
        var result = JsonSerializer.Deserialize(camera.GetRawText(), ModelJsonContext.Default.ActionZoneCamera);
        if (result is not null)
        {
            ActionZoneCameraController.Validate(result);
        }
        return result;
    }
    public static string Write(string json, ActionZoneCamera camera)
    {
        ActionZoneCameraController.Validate(camera);
        var document = JsonNode.Parse(json) as JsonObject ?? throw new JsonException("A scene document is required.");
        document["DesignCamera"] = JsonSerializer.SerializeToNode(camera, ModelJsonContext.Default.ActionZoneCamera);
        return document.ToJsonString();
    }
}
