using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathSceneDocument
{
    public static string Write(string pathsJson, IEnumerable<WorldModelInstance> models)
    {
        var node = JsonNode.Parse(pathsJson);
        var document = node as JsonObject ?? new JsonObject { ["Paths"] = node };
        var definitions = new JsonObject();
        foreach (var model in models.Where(model => !string.IsNullOrWhiteSpace(model.InternalPathDefinitionJson)))
        {
            _ = ControlInternalPathPersistence.Read(model.InternalPathDefinitionJson);
            definitions[model.InstanceId.ToString()] = model.InternalPathDefinitionJson;
        }
        document["InternalPathDefinitions"] = definitions;
        return document.ToJsonString();
    }
    public static Dictionary<Guid, string> Read(string json)
    {
        var result = new Dictionary<Guid, string>();
        if (JsonNode.Parse(json) is JsonObject document && document["InternalPathDefinitions"] is JsonObject entries)
        {
            foreach (var pair in entries)
            {
                Guid id = Guid.Parse(pair.Key);
                string definition = pair.Value!.GetValue<string>();
                _ = ControlInternalPathPersistence.Read(definition);
                result.Add(id, definition);
            }
        }
        return result;
    }
}
