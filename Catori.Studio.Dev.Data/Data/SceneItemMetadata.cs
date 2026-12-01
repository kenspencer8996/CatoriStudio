using System.Text.Json.Nodes;
using System.Text.Json;

namespace ViewDesignerTool.Objects.Data;

internal static class SceneItemMetadata
{
    internal static string? Normalize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return json;
        }
        try
        {
            var root = JsonNode.Parse(json) as JsonObject;
            if (root?["Properties"] is not JsonObject properties || properties["LegacyMetadata"] is not JsonValue legacy)
            {
                return json;
            }
            if (!legacy.TryGetValue<string>(out string? metadata) || string.IsNullOrWhiteSpace(metadata))
            {
                return json;
            }
            var unwrapped = JsonNode.Parse(metadata) as JsonObject;
            if (unwrapped is null)
            {
                return json;
            }
            // Preserve any properties edited after the legacy wrapper was introduced.
            var extras = new JsonObject();
            foreach (var property in properties)
            {
                if (property.Key is not ("LegacyMetadata" or "SchemaVersion" or "ControlType"))
                {
                    extras[property.Key] = property.Value?.DeepClone();
                }
            }
            if (extras.Count > 0)
            {
                if (unwrapped["ControlProperties"] is not JsonObject controlProperties)
                {
                    controlProperties = new JsonObject();
                    unwrapped["ControlProperties"] = controlProperties;
                }
                if (controlProperties["Properties"] is not JsonObject target)
                {
                    target = new JsonObject();
                    controlProperties["Properties"] = target;
                }
                foreach (var extra in extras)
                {
                    target[extra.Key] = extra.Value?.DeepClone();
                }
            }
            return unwrapped.ToJsonString();
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
