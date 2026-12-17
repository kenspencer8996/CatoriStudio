using System.Text.Json;
namespace CatoriInterfaces;
public static class KeyframeCommands
{
    public static List<KeyframeCommand> Read(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new ArgumentException("A keyframe action is required.");
        }
        string trimmed = input.Trim();
        if (trimmed[0] is not ('{' or '[' or '"'))
        {
            return new() { new KeyframeCommand(trimmed, default) };
        }
        using var document = JsonDocument.Parse(trimmed);
        var commands = new List<KeyframeCommand>();
        ReadElement(document.RootElement, commands);
        if (commands.Count == 0)
        {
            throw new ArgumentException("At least one keyframe action is required.");
        }
        return commands;
    }
    private static void ReadElement(JsonElement element, List<KeyframeCommand> result)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray())
            {
                ReadElement(child, result);
            }
            return;
        }
        if (element.ValueKind == JsonValueKind.String)
        {
            string name = element.GetString() ?? "";
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A keyframe action name is required.");
            }
            result.Add(new KeyframeCommand(name, default));
            return;
        }
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (property.Name.Equals("Actions", StringComparison.OrdinalIgnoreCase))
                {
                    ReadElement(property.Value, result);
                    return;
                }
            }
            foreach (var property in element.EnumerateObject())
            {
                if ((property.Name.Equals("Action", StringComparison.OrdinalIgnoreCase) || property.Name.Equals("ActionName", StringComparison.OrdinalIgnoreCase)) && property.Value.ValueKind == JsonValueKind.String)
                {
                    string name = property.Value.GetString() ?? "";
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        result.Add(new KeyframeCommand(name, element.Clone()));
                        return;
                    }
                }
            }
        }
        throw new ArgumentException("A keyframe must contain an action name or an Actions array.");
    }
    public static string Pack(string action, double angle = 0, double duration = 0, string parameters = "")
    {
        if (!double.IsFinite(angle) || !double.IsFinite(duration) || duration < 0 || duration > 3600)
        {
            throw new ArgumentException("Invalid keyframe angle or duration.");
        }
        var data = new System.Text.Json.Nodes.JsonObject
        {
            ["Action"] = action,
            ["Angle"] = angle,
            ["Duration"] = duration
        };
        if (!string.IsNullOrWhiteSpace(parameters))
        {
            data["Parameters"] = System.Text.Json.Nodes.JsonNode.Parse(parameters) as System.Text.Json.Nodes.JsonObject
                ?? throw new ArgumentException("Keyframe parameters must be a JSON object.");
        }
        return data.ToJsonString();
    }
    public static void Validate(IKeyframeAnimatable target, IEnumerable<KeyframeCommand> commands)
    {
        //var allowed = target.GetActions().ToHashSet(StringComparer.OrdinalIgnoreCase);
        var allowed = target.GetActions()
            .Select(GetActionName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var command in commands)
        {
            if (!allowed.Contains(command.Action))
            {
                throw new ArgumentException("Unsupported keyframe action: " + command.Action);
            }
        }
    }
    public static string GetActionName(string declaration)
    {
        const string suffix = "(string)";
        return declaration.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
            ? declaration[..^suffix.Length]
            : declaration;
    }
}
