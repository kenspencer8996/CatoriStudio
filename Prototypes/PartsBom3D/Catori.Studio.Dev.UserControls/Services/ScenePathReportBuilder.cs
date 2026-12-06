using System.Globalization;
using System.Text;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Services;

public static class ScenePathReportBuilder
{
    public static string Build(string location, IEnumerable<ViewSceneEntity> scenes, IEnumerable<SceneGeometryViewModel> geometry,
        IEnumerable<SceneControlEntity> controls, IReadOnlyDictionary<long, PathProductionSettings> settings)
    {
        var items = geometry.ToList();
        var actors = controls.ToList();
        var names = items.ToDictionary(item => item.SceneGeometryId, item => item.ItemName);
        foreach (var actor in actors)
        {
            names.TryAdd(actor.SceneControlId, actor.ControlName);
        }
        string Describe(long? id) => id.HasValue ? (names.TryGetValue(id.Value, out string? name) ? name : "Unknown") + $" (ID {id})" : "None";
        var text = new StringBuilder();
        text.AppendLine("LOCATION: " + location);
        text.AppendLine("Current scene geometry includes edits in the open designer. Path settings are read from saved settings.");
        foreach (var scene in scenes.OrderBy(scene => scene.Ordinal).ThenBy(scene => scene.LayoutSceneId))
        {
            text.AppendLine();
            text.AppendLine($"SCENE: {scene.SceneName} (ID {scene.LayoutSceneId})");
            text.AppendLine($"  Included in generation: {scene.IsActive}; Order: {scene.Ordinal}; Auto transition: {scene.AutoTransition}");
            text.AppendLine("  Background: " + scene.BackgroundImagePath);
            if (!string.IsNullOrWhiteSpace(scene.UserControlXamlPath))
            {
                text.AppendLine("  User control: " + scene.UserControlXamlPath);
            }
            var paths = items.Where(item => item.SceneId == scene.LayoutSceneId && item.ItemType == "Path")
                .OrderBy(item => item.SceneGeometryId).ToList();
            text.AppendLine($"  Paths: {paths.Count}");
            foreach (var path in paths)
            {
                var value = settings.TryGetValue(path.SceneGeometryId, out var saved)
                    ? saved : new PathProductionSettings { SourceLayoutItemId = path.SceneGeometryId };
                text.AppendLine();
                text.AppendLine($"  PATH: {path.ItemName} (ID {path.SceneGeometryId})");
                try
                {
                    var actor = PathAnimationControlResolver.Resolve(path, actors, items, settings);
                    text.AppendLine("    Animated object: " + (actor == null ? "Unassigned or ambiguous" : Describe(actor.SceneControlId)));
                }
                catch (Exception exception)
                {
                    text.AppendLine("    Animated object error: " + exception.Message);
                }
                text.AppendLine("    Action: " + value.Action);
                text.AppendLine("    Target path: " + Describe(value.TargetLayoutItemId));
                text.AppendLine("    Object to move: " + (value.TargetControlId.HasValue ? Describe(value.TargetControlId) : "Same object"));
                text.AppendLine("    Target scene: " + (value.TargetSceneId.HasValue
                    ? scenes.FirstOrDefault(target => target.LayoutSceneId == value.TargetSceneId)?.SceneName + $" (ID {value.TargetSceneId})" : "None"));
                text.AppendLine("    Target location ID: " + (value.TargetViewId?.ToString(CultureInfo.InvariantCulture) ?? "None"));
                text.AppendLine($"    Deferred: {value.IsDeferred}; Start delay: {Number(value.StartDelaySeconds)} s; Target delay: {Number(value.TargetDelaySeconds)} s");
                text.AppendLine($"    Duration: {Number(value.DurationSeconds)} s; Speed ratio: {Number(value.SpeedRatio)}");
                text.AppendLine($"    Rotate with path: {value.RotateWithPath}; Auto reverse: {value.AutoReverse}");
                text.AppendLine($"    Acceleration: {Number(value.AccelerationRatio)}; Deceleration: {Number(value.DecelerationRatio)}");
                text.AppendLine($"    Animated size: {Optional(value.ControlWidth)} x {Optional(value.ControlHeight)}; Animation Z-index: {value.ZIndex}");
                text.AppendLine($"    Landing gear: retract on start={value.RetractLandingGearOnStart}; lower on start={value.LowerLandingGearOnStart}; lower on end={value.LowerLandingGearOnEnd}");
                text.AppendLine($"    Geometry: X={Number(path.X)}, Y={Number(path.Y)}, Width={Number(path.Width)}, Height={Number(path.Height)}, Rotation={Number(path.RotationDegrees)}, Z-index={path.ZIndex}");
                text.AppendLine($"    Visible: {path.IsVisible}; Locked: {path.IsLocked}; Major type: {path.MajorItemType}; Container ID: {path.SceneContainerId}");
                text.AppendLine($"    Saved points: {path.CurrentPoints.Count}");
                foreach (var point in path.CurrentPoints.OrderBy(point => point.PointIndex))
                {
                    text.AppendLine($"      {point.PointIndex}: ({Number(point.X)}, {Number(point.Y)})");
                }
                if (!string.IsNullOrWhiteSpace(path.Notes))
                {
                    text.AppendLine("    Notes: " + path.Notes);
                }
                text.AppendLine("    Path definition: " + (path.ItemDataJson ?? "None"));
            }
        }
        return text.ToString();
    }

    private static string Number(double value)
    {
        return value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string Optional(double? value)
    {
        return value.HasValue ? Number(value.Value) : "Use object size";
    }
}
