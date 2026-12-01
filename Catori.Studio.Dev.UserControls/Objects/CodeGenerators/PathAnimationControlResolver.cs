using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class PathAnimationControlResolver
{
    public static SceneControlEntity? Resolve(SceneGeometryViewModel path,
        IEnumerable<SceneControlEntity> controls, IEnumerable<SceneGeometryViewModel> paths,
        IReadOnlyDictionary<long, PathProductionSettings> settings)
    {
        return ResolveCore(path, controls.ToList(), paths.ToList(), settings, new HashSet<long>());
    }

    private static SceneControlEntity? ResolveCore(SceneGeometryViewModel path,
        List<SceneControlEntity> controls, List<SceneGeometryViewModel> paths,
        IReadOnlyDictionary<long, PathProductionSettings> settings, HashSet<long> visited)
    {
        if (!visited.Add(path.SceneGeometryId))
        {
            return null;
        }
        var sceneControls = controls.Where(control => control.SceneId == path.SceneId).ToList();
        var explicitObjects = settings.Values.Where(value => value.Action == "StartPath"
            && value.TargetLayoutItemId == path.SceneGeometryId && value.TargetControlId.HasValue)
            .Select(value => value.TargetControlId!.Value).Distinct().ToList();
        if (explicitObjects.Count > 1)
        {
            throw new InvalidOperationException($"Path '{path.ItemName}' has conflicting objects selected by its incoming links.");
        }
        if (explicitObjects.Count == 1)
        {
            return sceneControls.SingleOrDefault(control => control.SceneControlId == explicitObjects[0])
                ?? throw new InvalidOperationException($"Path '{path.ItemName}' references an object that is missing from this scene.");
        }
        var assigned = sceneControls.Where(control => control.ControlProperties.Properties.Any(property =>
            property.Key.EndsWith("PathLayoutItemId", StringComparison.OrdinalIgnoreCase)
            && long.TryParse(property.Value, out long id) && id == path.SceneGeometryId)).ToList();
        if (assigned.Count == 1)
        {
            return assigned[0];
        }
        if (assigned.Count > 1)
        {
            return null;
        }
        string? target = SceneControlPropertiesSerializer.Deserialize(path.MetadataJson).GetProperty("AnimationTargetName");
        if (!string.IsNullOrWhiteSpace(target))
        {
            return sceneControls.SingleOrDefault(control => control.ControlName == target);
        }
        var incoming = paths.Where(source => source.SceneId == path.SceneId
            && settings.TryGetValue(source.SceneGeometryId, out var value)
            && value.Action == "StartPath" && value.TargetLayoutItemId == path.SceneGeometryId).ToList();
        if (incoming.Count == 1)
        {
            return ResolveCore(incoming[0], controls, paths, settings, visited);
        }
        return incoming.Count == 0 && sceneControls.Count == 1 ? sceneControls[0] : null;
    }
}
