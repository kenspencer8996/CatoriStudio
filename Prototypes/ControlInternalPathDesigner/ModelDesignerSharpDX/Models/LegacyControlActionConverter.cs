using System.Text.Json;
using System.Text.Json.Serialization;
namespace ModelDesignerSharpDX.Models;
// Only old persisted numeric identities use this enum. Execution and editors use strings.
public sealed class LegacyControlActionConverter : JsonConverter<string>
{
    public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            return reader.GetString() ?? throw new JsonException("An action name is required.");
        }
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out int value) && Enum.IsDefined(typeof(ControlAction), value))
        {
            return ((ControlAction)value).ToString();
        }
        throw new JsonException("Invalid legacy keyframe action.");
    }
    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }
}
