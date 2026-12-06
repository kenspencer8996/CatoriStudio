using System.Text.Json;
using System.Text.Json.Nodes;
using CatoriInterfaces;
namespace CatoriUCLibrary.Views.Airliner3D;
public static class AirlinerKeyframeInput
{
    public static KeyframeActionsEntity Parse(string input)
    {
        string trimmed = input?.Trim() ?? throw new ArgumentNullException(nameof(input));
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
        {
            var node = JsonNode.Parse(trimmed) ?? throw new ArgumentException("Empty keyframe definition.");
            NormalizeLegacyActions(node);
            input = node.ToJsonString();
        }
        var result = new KeyframeActionsEntity();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        foreach (var command in KeyframeCommands.Read(input))
        {
            if (!Enum.TryParse<ActionEnum>(command.Action, true, out var action) || !Enum.IsDefined(action))
            {
                throw new ArgumentException("Unknown aircraft action: " + command.Action);
            }
            var data = command.Parameters.ValueKind == JsonValueKind.Object
                ? JsonNode.Parse(command.Parameters.GetRawText())!.AsObject() : new JsonObject();
            var parameters = data.FirstOrDefault(pair => pair.Key.Equals("Parameters", StringComparison.OrdinalIgnoreCase)).Value as JsonObject;
            if (parameters is not null)
            {
                foreach (var pair in parameters.ToArray())
                {
                    data[pair.Key] = pair.Value?.DeepClone();
                }
            }
            data["Action"] = action.ToString();
            var definition = JsonSerializer.Deserialize<KeyframeActionDefinition>(data.ToJsonString(), options)!;
            if (!double.IsFinite(definition.Angle) || !double.IsFinite(definition.Duration) || definition.Duration < 0
                || !double.IsFinite(definition.Scale) || definition.Scale <= 0 || !double.IsFinite(definition.ElevationDegrees))
            {
                throw new ArgumentException("Aircraft keyframe parameters must be finite and valid.");
            }
            result.Actions.Add(definition);
        }
        return result;
    }
    private static void NormalizeLegacyActions(JsonNode node)
    {
        if (node is JsonObject data)
        {
            foreach (var pair in data.ToArray())
            {
                if (pair.Key.Equals("Action", StringComparison.OrdinalIgnoreCase) && pair.Value is JsonValue value && value.TryGetValue<int>(out int number))
                {
                    if (!Enum.IsDefined(typeof(ActionEnum), number))
                    {
                        throw new ArgumentException("Invalid saved aircraft action.");
                    }
                    data[pair.Key] = ((ActionEnum)number).ToString();
                }
                else if (pair.Value is not null)
                {
                    NormalizeLegacyActions(pair.Value);
                }
            }
        }
        else if (node is JsonArray array)
        {
            foreach (var child in array.OfType<JsonNode>())
            {
                NormalizeLegacyActions(child);
            }
        }
    }
}
