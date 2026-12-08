using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
using ModelDesignerSharpDX.Parts;
namespace ModelDesignerSharpDX.Services;

public sealed record CommunityImportResult(int Models, int Paths);
public static class CommunitySceneImport
{
    public static string Prepare(string current, string imported)
    {
        if (!WorldSceneState.IsSceneDocument(imported)) throw new InvalidDataException("Choose a saved community containing scene objects.");
        var models = SceneWorldDocument.ReadModels(imported);
        WorldAttachment.Validate(models);
        if (models.Count == 0 || models.Any(m => m.InstanceId == Guid.Empty) || models.Select(m => m.InstanceId).Distinct().Count() != models.Count)
            throw new InvalidDataException("The community needs objects with unique, nonempty identities.");
        var paths = WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(imported));
        var zones = ActionZoneDocument.Read(imported);
        var modelIds = models.ToDictionary(m => m.InstanceId, _ => Guid.NewGuid());
        var ids = new Dictionary<Guid, Guid>(modelIds);
        foreach (var path in paths) ids.Add(path.PathId, Guid.NewGuid());
        foreach (var zone in zones) ids.Add(zone.Id, Guid.NewGuid());
        var data = new WorldObjectClipboardData { Models = models, Paths = paths, PartProgram = Part3DSceneDocument.Read(imported) };
        var parts = Part3DClipboard.Prepare(Part3DSceneDocument.Read(current), data, modelIds);
        var incoming = JsonNode.Parse(imported)!.AsObject();
        incoming["SceneWorldModels"] = JsonSerializer.SerializeToNode(data.Models, ModelJsonContext.Default.ListWorldModelInstance);
        incoming["SceneWorldPaths"] = JsonNode.Parse(WorldPathSerialization.Write(paths));
        Remap(incoming, ids);
        var addedModels = SceneWorldDocument.ReadModels(incoming.ToJsonString());
        foreach (var model in addedModels.Where(m => IndustrialLotDocument.IsLot(m.ModelPath)))
        {
            var lot = IndustrialLotDocument.Read(model.ModelPath);
            lot.FrontageStreetInstanceId = modelIds.GetValueOrDefault(lot.FrontageStreetInstanceId);
            model.ModelPath = IndustrialLotDocument.Encode(lot);
        }
        var allModels = SceneWorldDocument.ReadModels(current).Concat(addedModels).ToList();
        var allPaths = WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(current))
            .Concat(WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(incoming.ToJsonString()))).ToList();
        var allZones = ActionZoneDocument.Read(current).Concat(ActionZoneDocument.Read(incoming.ToJsonString())).ToList();
        WorldAttachment.Validate(allModels);
        string merged = SceneWorldDocument.Write(current, allModels, allPaths);
        merged = ActionZoneDocument.Write(merged, allZones);
        return Part3DSceneDocument.Write(merged, parts, allModels);
    }
    private static void Remap(JsonNode? node, IReadOnlyDictionary<Guid, Guid> ids)
    {
        if (node is JsonObject obj)
        {
            foreach (var property in obj.ToArray())
            {
                if (property.Value is JsonValue value && value.TryGetValue<string>(out var text) && Guid.TryParse(text, out var id) && ids.TryGetValue(id, out var replacement))
                    obj[property.Key] = replacement.ToString();
                else Remap(property.Value, ids);
            }
        }
        else if (node is JsonArray array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                if (array[i] is JsonValue value && value.TryGetValue<string>(out var text) && Guid.TryParse(text, out var id) && ids.TryGetValue(id, out var replacement))
                    array[i] = replacement.ToString();
                else Remap(array[i], ids);
            }
        }
    }
    public static CommunityImportResult Import(ModelWorldSharpDXUC world, string imported)
    {
        string before = WorldSceneState.Capture(world);
        string merged = Prepare(before, imported);
        try
        {
            WorldSceneState.Load(world, merged);
            world.FitWorld();
            world.Models.NotifyChanged();
        }
        catch
        {
            WorldSceneState.Load(world, before);
            throw;
        }
        return new(SceneWorldDocument.ReadModels(imported).Count, WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(imported)).Count);
    }
}
