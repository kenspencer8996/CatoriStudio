using Catori.Studio.Dev.Data.Data;
using CatoriApp.Core.Objects.Production;
using CatoriApp.Game.Objects.AnimationOnPath;
using System.Windows.Media;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public sealed partial class CodeGenerationTemplateRenderer_Controls
{
    private string RenderAnimation(SceneGeometryViewModel item, string scene, IReadOnlyList<SceneGeometryViewModel> sceneItems)
    {
        try
        {
            //string name = _names[item];
            //var settings = _input.PathSettings.GetValueOrDefault(item.SceneGeometryId) ?? new PathProductionSettings();
            //if (settings.DurationSeconds <= 0 || settings.SpeedRatio <= 0 || settings.StartDelaySeconds < 0
            //    || settings.TargetDelaySeconds < 0 || settings.AccelerationRatio < 0 || settings.DecelerationRatio < 0
            //    || settings.AccelerationRatio + settings.DecelerationRatio > 1)
            //    throw new InvalidOperationException($"Invalid animation timing on '{item.ItemName}'.");
            //var component = _input.Components.GetValueOrDefault(item.SceneGeometryId);
            //var part = _input.Parts.GetValueOrDefault(item.SceneGeometryId);
            //double width = settings.ControlWidth ?? component?.InitialWidth ?? 100;
            //double height = settings.ControlHeight ?? component?.InitialHeight ?? 100;
            //if (width <= 0 || height <= 0)
            //    throw new InvalidOperationException($"Invalid control size on '{item.ItemName}'.");
            //var paths = LayoutItemPathSetSerializer.Parse(item.ItemDataJson);
            //var pathExpressions = new List<string>();
            //int index = 0;
            //foreach (var path in paths.Paths.OrderBy(path => path.Order))
            //{
            //    _ = Geometry.Parse(path.WpfPath);
            //    string key = name + "Geometry" + index++;
            //    _resources.Add(RenderTemplate("Geometry", ("key", key), ("data", Xml(path.WpfPath))));
            //    pathExpressions.Add(RenderTemplate("AnimationPath", ("key", Literal(key)), ("partName", Literal(path.PartName))));
            //}
            //string action = settings.Action;
            //string target = string.Empty;
            //if (!Enum.TryParse<ProductionAction>(action, true, out var parsedAction) || !Enum.IsDefined(parsedAction))
            //    throw new InvalidOperationException($"Unknown action '{action}' on '{item.ItemName}'.");
            //action = parsedAction.ToString();
            //if (parsedAction == ProductionAction.TransitionToScene)
            //{
            //    if (settings.TargetSceneId is not long sceneId
            //        || !_input.Scenes.Any(candidate => candidate.IsActive && candidate.LayoutSceneId == sceneId
            //            && candidate.ViewId == _input.View.ViewId))
            //        throw new InvalidOperationException($"Path '{item.ItemName}' targets missing or inactive scene {settings.TargetSceneId}, or a scene outside this location. Choose an active target in Production Settings or re-enable the target scene.");
            //    target = sceneId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            //}
            //else if (settings.TargetViewId is long locationId)
            //    target = (_input.Views.SingleOrDefault(location => location.ViewId == locationId)
            //        ?? throw new InvalidOperationException($"Path '{item.ItemName}' targets missing location {locationId}. Correct its transition target in Studio before generating.")).ViewName;
            //else if (settings.TargetLayoutItemId is long targetId)
            //    target = Identity(FindTarget(targetId, sceneItems));
            //var pickups = _input.Robots.Where(robot => robot.Value.PickupPathItemId == item.SceneGeometryId).ToList();
            //if (pickups.Count > 1)
            //    throw new InvalidOperationException($"Multiple pickup robots use '{item.ItemName}'.");
            //if (action == "None" && pickups.Count == 1)
            //{
            //    action = "Pickup";
            //    target = Identity(FindTarget(pickups[0].Key, sceneItems));
            //}
            //if (action != "None" && string.IsNullOrEmpty(target))
            //    throw new InvalidOperationException($"Action '{action}' on '{item.ItemName}' requires a target.");
            //var callbacks = new List<string>();
            //if (settings.LowerLandingGearOnStart || settings.RetractLandingGearOnStart)
            //    callbacks.Add(RenderTemplate("LandingGear", ("name", name), ("event", "Started"), ("lower", Bool(settings.LowerLandingGearOnStart))));
            //if (settings.LowerLandingGearOnEnd)
            //    callbacks.Add(RenderTemplate("LandingGear", ("name", name), ("event", "Completed"), ("lower", "true")));
            //string options = RenderTemplate("PathOptionsConfigured", ("name", name), ("duration", Number(settings.DurationSeconds)),
            //    ("autoReverse", Bool(settings.AutoReverse)), ("startDelay", Number(settings.StartDelaySeconds)),
            //    ("rotate", Bool(settings.RotateWithPath)), ("speed", Number(settings.SpeedRatio)),
            //    ("acceleration", Number(settings.AccelerationRatio)), ("deceleration", Number(settings.DecelerationRatio)),
            //    ("width", Number(width)), ("height", Number(height)), ("z", Number(settings.ZIndex)),
            //    ("callbacks", string.Join("\n", callbacks)));
            //_setup.Add(RenderTemplate("AnimationSetup", ("options", options), ("sceneName", scene), ("name", name),
            //    ("identity", Literal(Identity(item))), ("partName", Literal(part?.PartName ?? component?.Name ?? item.ItemName)),
            //    ("target", Literal(target)), ("action", action), ("paths", string.Join("\n", pathExpressions)),
            //    ("selection", paths.SelectionMode.ToString())));
            //if (settings.IsDeferred || item.IsVisible == false)
            //    _setup.Add(RenderTemplate("DeferredPath", ("sceneName", scene), ("identity", Literal(Identity(item)))));
            //if (action == "StartPath")
            //    _setup.Add(RenderTemplate("PathHandoff", ("sceneName", scene), ("source", Literal(Identity(item))),
            //        ("target", Literal(target)), ("delay", Number(settings.TargetDelaySeconds))));
            //string visual = RenderControl(item, name + "Product", $"Width=\"{Number(width)}\" Height=\"{Number(height)}\"",
            //    scene, sceneItems, component, part?.ImagePath ?? component?.ImagePath ?? string.Empty);
            //return RenderTemplate("AnimationHost", ("name", name), ("width", Number(width)), ("height", Number(height)),
            //    ("left", Number(-width / 2)), ("top", Number(-height / 2)), ("z", Number(settings.ZIndex)), ("control", visual));

        }
        catch (Exception ex)
        {
            CodeGenCommon.LogFailure($"Error rendering animation for '{item.ItemName}' in scene '{scene}'", ex);

            return "";
        }
        return "";
    }
}
