using System.Text.Json.Serialization;
namespace CatoriInterfaces.Parts;
[JsonSourceGenerationOptions(WriteIndented = true, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Part3DProgram))]
[JsonSerializable(typeof(Part3DVisual))]
[JsonSerializable(typeof(List<Part3DPlacement>))]
public partial class Part3DJsonContext : JsonSerializerContext
{
}
