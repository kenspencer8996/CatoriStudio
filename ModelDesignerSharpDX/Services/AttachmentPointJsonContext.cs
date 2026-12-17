using System.Text.Json.Serialization;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(AttachmentPointAssetDefault))]
[JsonSerializable(typeof(AttachmentPointCollection))]
public partial class AttachmentPointJsonContext : JsonSerializerContext
{
}
