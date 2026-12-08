using System.Text.Json;
using System.Text.Json.Nodes;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Services;
public static class WorldSceneState
{
    public const string Empty = "{\"SceneWorldModels\":[],\"SceneWorldPaths\":[]}";
    public static bool IsSceneDocument(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("SceneWorldModels", out _);
    }
    public static string Capture(ModelWorldSharpDXUC world, string previous = "")
    {
        world.CommitPathEdits();
        string json = string.IsNullOrWhiteSpace(previous) ? "{}" : previous;
        json = ActionZoneDocument.Write(json, world.ActionZones.Items);
        json = SceneWorldDocument.Write(json, world.Models.Items, world.Paths.Items);
        json = ModelDesignerSharpDX.Parts.Part3DSceneDocument.Write(json, world.Parts.Capture(), world.Models.Items);
        return SceneDesignCameraDocument.Write(json, world.ActionZones.Camera.Capture());
    }
    public static void Load(ModelWorldSharpDXUC world, string json)
    {
        json = string.IsNullOrWhiteSpace(json) ? Empty : json;
        var models = SceneWorldDocument.ReadModels(json);
        string paths = ActionZoneDocument.WriteWorld(SceneWorldDocument.ReadPaths(json), ActionZoneDocument.Read(json), models.Where(m => m.IsAvatar).Select(m => m.InstanceId));
        paths = ModelDesignerSharpDX.Parts.Part3DSceneDocument.Write(paths, ModelDesignerSharpDX.Parts.Part3DSceneDocument.Read(json));
        _ = WorldPathSerialization.Read(paths);
        var camera = SceneDesignCameraDocument.Read(json);
        world.CloseToolPanels();
        world.Playback.Stop();
        world.Models.Load(models);
        world.LoadPaths(paths);
        if (camera is not null)
        {
            world.ActionZones.Camera.Apply(camera);
        }
        else if (models.Count > 0)
        {
            world.FitWorld();
        }
        else
        {
            world.Designer.FitBounds(new System.Windows.Media.Media3D.Rect3D(-10, -10, 0, 20, 20, 10));
        }
    }
    public static bool HasLegacyImport(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }
        using var document = JsonDocument.Parse(json);
        return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("ViewWorldLegacyImported", out var marker) && marker.ValueKind == JsonValueKind.True;
    }
    public static string MarkLegacyImport(string json)
    {
        var document = JsonNode.Parse(json)!.AsObject();
        document["ViewWorldLegacyImported"] = true;
        return document.ToJsonString();
    }
}
