using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

// The legacy view stores model rows separately from its extensible paths document.
public static class AttachmentPointSceneDocument
{
    public static string Write(string json, IEnumerable<WorldModelInstance> models)
    {
        var node = JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "[]" : json);
        var document = node as JsonObject ?? new JsonObject { ["Paths"] = node };
        var definitions = new JsonObject();
        foreach (var model in models)
        {
            AttachmentPointDocument.Validate(model.AttachmentPoints);
            definitions.Add(model.InstanceId.ToString(), JsonSerializer.SerializeToNode(model.AttachmentPoints, AttachmentPointJsonContext.Default.AttachmentPointCollection));
        }
        document["AttachmentPointDefinitions"] = definitions;
        return document.ToJsonString();
    }

    public static Dictionary<Guid, AttachmentPointCollection> Read(string json)
    {
        var result = new Dictionary<Guid, AttachmentPointCollection>();
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }
        if (JsonNode.Parse(json) is JsonObject document && document.ContainsKey("AttachmentPointDefinitions"))
        {
            if (document["AttachmentPointDefinitions"] is not JsonObject definitions)
            {
                throw new JsonException("Attachment definitions must be a model-to-points object.");
            }
            foreach (var definition in definitions)
            {
                Guid owner = Guid.Parse(definition.Key);
                if (owner == Guid.Empty || definition.Value is null)
                {
                    throw new ArgumentException("Attachment definitions require a scene model and a point collection.");
                }
                var points = JsonSerializer.Deserialize(definition.Value.ToJsonString(), AttachmentPointJsonContext.Default.AttachmentPointCollection)
                    ?? throw new JsonException("Attachment points cannot be null.");
                AttachmentPointDocument.Validate(points);
                result.Add(owner, points);
            }
        }
        return result;
    }

    public static void Apply(IEnumerable<WorldModelInstance> models, string json)
    {
        var definitions = Read(json);
        foreach (var model in models)
        {
            if (definitions.TryGetValue(model.InstanceId, out var points))
            {
                model.AttachmentPoints = AttachmentPointDocument.Copy(points);
            }
        }
    }
}
