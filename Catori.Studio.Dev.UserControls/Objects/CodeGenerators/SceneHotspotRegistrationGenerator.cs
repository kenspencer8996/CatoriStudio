using System.Globalization;
using System.Text;
using Catori.Studio.Dev.Data;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class SceneHotspotRegistrationGenerator
{
    public static (string View, string Controller) Render(IEnumerable<SceneGeometryViewModel> hotspots,
        IReadOnlyCollection<ViewSceneEntity> scenes, string controllerName, string canvasName,
        Func<SceneGeometryViewModel, string> controlName)
    {
        var view = new StringBuilder();
        var controller = new StringBuilder();
        var viewHotspots = ViewHotspotRegistrationGenerator.Render(hotspots, controllerName, canvasName, controlName);
        view.Append(viewHotspots.View);
        controller.Append(viewHotspots.Controller);
        foreach (var hotspot in hotspots.Where(item => !GeometryGenerationEligibility.IsUndrawnHotspot(item)))
        {
            var properties = SceneControlPropertiesSerializer.Deserialize(hotspot.MetadataJson);
            string? action = properties.GetProperty("ActionType");
            if (action != "6" && !string.Equals(action, "ChangeScene", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (!long.TryParse(properties.GetProperty("Target"), out long sceneId)
                || !scenes.Any(scene => scene.LayoutSceneId == sceneId))
            {
                throw new InvalidOperationException($"Hotspot '{hotspot.ItemName}' requires a target scene in this location.");
            }
            (string Key, string Value)[] values =
            [
                ("DropTargetName", controllerName + "DropTarget"),
                ("CanvasName", canvasName),
                ("ControlName", controlName(hotspot)),
                ("TargetSceneId", sceneId.ToString(CultureInfo.InvariantCulture))
            ];
            view.AppendLine(CodeGeneratorBase.RenderTemplate("SceneHotspotRegistration", values));
            controller.AppendLine(CodeGeneratorBase.RenderTemplate("ControllerHotspotRegistration", values));
        }
        return (view.ToString(), controller.ToString());
    }
}
