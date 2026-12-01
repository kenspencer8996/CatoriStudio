using CatoriUCLibrary.Objects;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Catori.Studio.Dev.Data;

/// <summary>Converts stored scene-control JSON to the shared property bag and back.</summary>
public static class SceneControlPropertiesSerializer
{
    public static ControlProperties Deserialize(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new ControlProperties();
        }
        JsonNode? parsed = JsonNode.Parse(json);
        if (parsed is null)
        {
            return new ControlProperties();
        }
        if (parsed is not JsonObject root)
        {
            throw new JsonException("Scene control properties must be a JSON object.");
        }
        var result = new ControlProperties();
        if (root.ContainsKey("Properties") && root["Properties"] is null)
        {
            return result;
        }
        if (root.ContainsKey("Properties") && root["Properties"] is not JsonObject)
        {
            throw new JsonException("The Properties field must be a JSON object.");
        }
        if (root["Properties"] is JsonObject properties)
        {
            ReadValues(properties, result);
            string? legacy = result.GetProperty("LegacyMetadata");
            if (!string.IsNullOrWhiteSpace(legacy))
            {
                if (JsonNode.Parse(legacy) is not JsonObject legacyValues)
                {
                    throw new JsonException("Legacy scene control metadata must be a JSON object.");
                }
                var promoted = new ControlProperties();
                ReadValues(legacyValues, promoted);
                foreach (var property in promoted.Properties)
                {
                    result.Properties.TryAdd(property.Key, property.Value);
                }
            }
        }
        else
        {
            // Older controls stored component metadata directly rather than in a property bag.
            ReadValues(root, result);
        }
        return result;
    }

    public static string Serialize(ControlProperties properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        if (properties.Properties is null)
        {
            throw new InvalidOperationException("The control property dictionary cannot be null.");
        }
        return JsonSerializer.Serialize(properties);
    }

    /// <summary>Provides the metadata shape used by existing Studio control factories and generators.</summary>
    public static string ToMetadataJson(ControlProperties properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        var metadata = new JsonObject();
        string? legacy = properties.GetProperty("LegacyMetadata");
        if (!string.IsNullOrWhiteSpace(legacy))
        {
            metadata = JsonNode.Parse(legacy) as JsonObject
                ?? throw new JsonException("Legacy scene control metadata must be a JSON object.");
        }
        foreach (var property in properties.Properties)
        {
            if (property.Key == "LegacyMetadata")
            {
                continue;
            }
            bool nativeValue = property.Key is "StudioLayoutComponentId" or "PanelMode" or "ActivationRadius"
                or "StartActivity" or "Role" or "TaxiPathLayoutItemId" or "TicketCost"
                or "PersonIsDragEnabled" or "PersonArmEditingEnabled" or "IsFacingRight" or "FollowPathDirection" or "ControlProperties";
            if (nativeValue)
            {
                bool booleanValue = property.Key is "PersonIsDragEnabled" or "PersonArmEditingEnabled" or "IsFacingRight" or "FollowPathDirection";
                metadata[property.Key] = booleanValue && bool.TryParse(property.Value, out bool boolean)
                    ? JsonValue.Create(boolean) : JsonNode.Parse(property.Value);
            }
            else
            {
                metadata[property.Key] = property.Value;
            }
        }
        return metadata.ToJsonString();
    }

    private static void ReadValues(JsonObject source, ControlProperties target)
    {
        foreach (var property in source)
        {
            string value = property.Value is JsonValue scalar && scalar.TryGetValue<string>(out string? text)
                ? text ?? string.Empty
                : property.Value?.ToJsonString() ?? "null";
            target.AddProperty(property.Key, value);
        }
    }
}
