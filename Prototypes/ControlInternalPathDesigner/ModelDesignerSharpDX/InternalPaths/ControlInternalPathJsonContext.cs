using System.Text.Json.Serialization;
namespace ModelDesignerSharpDX.InternalPaths;
[JsonSourceGenerationOptions(WriteIndented = true, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(ControlInternalPathDefinition))]
[JsonSerializable(typeof(ControlInternalPathAssetDefault))]
public partial class ControlInternalPathJsonContext : JsonSerializerContext
{
}
