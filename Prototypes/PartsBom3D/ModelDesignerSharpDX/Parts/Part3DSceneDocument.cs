using System.Text.Json;
using System.Text.Json.Nodes;
using CatoriInterfaces.Parts;
namespace ModelDesignerSharpDX.Parts;
public static class Part3DSceneDocument
{
    public static Part3DProgram Read(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Part3DProgram();
        }
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("Part3DProgram", out var program)
            ? Part3DDocuments.Read(program.GetRawText()) : new Part3DProgram();
    }
    public static List<ModelDesignerSharpDX.Models.WorldModelInstance> ReadInstances(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new();
        }
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("Part3DInstances", out var models)
            ? JsonSerializer.Deserialize(models.GetRawText(), ModelDesignerSharpDX.Services.ModelJsonContext.Default.ListWorldModelInstance) ?? new() : new();
    }
    public static string WithoutProgram(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return json;
        }
        var document = JsonNode.Parse(json)!.AsObject();
        document.Remove("Part3DProgram");
        return document.ToJsonString();
    }
    public static string Write(string json, Part3DProgram program, IEnumerable<ModelDesignerSharpDX.Models.WorldModelInstance>? models = null)
    {
        var node = JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "[]" : json);
        var document = node as JsonObject ?? new JsonObject { ["Paths"] = node };
        document["Part3DProgram"] = JsonNode.Parse(Part3DDocuments.Write(program));
        if (models is not null)
        {
            document["Part3DInstances"] = JsonSerializer.SerializeToNode(models.Where(model => model.PartKey != Guid.Empty || model.ParentInstanceId != Guid.Empty).ToList(), ModelDesignerSharpDX.Services.ModelJsonContext.Default.ListWorldModelInstance);
        }
        return document.ToJsonString();
    }
}
