using System.Text.Json;
namespace CatoriInterfaces;
public sealed record KeyframeCommand(string Action, JsonElement Parameters)
{
    public double Number(string name, double fallback = 0, double minimum = -360, double maximum = 3600)
    {
        if (!TryGet(name, out var value))
        {
            return fallback;
        }
        if (!value.TryGetDouble(out double number) || !double.IsFinite(number) || number < minimum || number > maximum)
        {
            throw new ArgumentException("Invalid keyframe parameter: " + name);
        }
        return number;
    }
    public bool TryGet(string name, out JsonElement value)
    {
        if (Parameters.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in Parameters.EnumerateObject())
            {
                if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
            foreach (var property in Parameters.EnumerateObject())
            {
                if (property.Name.Equals("Parameters", StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.Object)
                {
                    foreach (var parameter in property.Value.EnumerateObject())
                    {
                        if (parameter.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                        {
                            value = parameter.Value;
                            return true;
                        }
                    }
                }
            }
        }
        value = default;
        return false;
    }
    public string Json => Parameters.ValueKind == JsonValueKind.Object ? Parameters.GetRawText() : JsonSerializer.Serialize(Action);
}
