using System.Text.Json.Serialization;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(IndustrialLotDefinition))]
[JsonSerializable(typeof(BuildingDefinition))]
[JsonSerializable(typeof(WorldObjectClipboardData))]
[JsonSerializable(typeof(StreetBlockDefinition))]
[JsonSerializable(typeof(List<ActionZone>))]
[JsonSerializable(typeof(List<WorldModelInstance>))]
[JsonSerializable(typeof(List<ModelMapEntity>))]
[JsonSerializable(typeof(List<ModelPlacement>))]
[JsonSerializable(typeof(List<SceneComponentDefinition>))]
public partial class ModelJsonContext : JsonSerializerContext
{
}
