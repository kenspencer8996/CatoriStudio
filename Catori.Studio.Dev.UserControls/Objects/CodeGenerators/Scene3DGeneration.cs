using Catori.Studio.Dev.Data.Entities;
using CatoriUCLibrary.Views.Room3D;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class Scene3DGeneration
{
    public static string NavigationRegistration(ViewSceneEntity scene, string canvasName, IEnumerable<ViewSceneEntity> scenes)
    {
        if (string.IsNullOrWhiteSpace(scene.UserControlXamlPath))
        {
            return ModelDesignerSharpDX.Services.WorldSceneState.IsSceneDocument(scene.Scene3DJson)
                ? ModelWorldPathGeneration.KeyframeBinding("_view." + canvasName + "UserControl") + ScenePart3DGeneration.Initializers(scene, "_view." + canvasName + "UserControl", false) : "";
        }
        var control = Catori.Studio.Dev.UserControls.Objects.SceneUserControlSource.Read(scene.UserControlXamlPath);
        if (!control.IsSharpDX)
        {
            return "";
        }
        var ids = scenes.Select(item => item.LayoutSceneId).ToHashSet();
        foreach (var hotspot in RoomSceneCodec.Read(scene.Scene3DJson).Hotspots)
        {
            if (!ids.Contains(hotspot.TargetSceneId))
            {
                throw new InvalidOperationException($"3D hotspot '{hotspot.Name}' requires a target scene included in this location's generation.");
            }
        }
        return "_view." + canvasName + "UserControl.SceneTransitionRequested += TransitionToScene;" + Environment.NewLine + ModelSceneGeneration.Initializers(scene, canvasName) + SceneComponentGeneration.Initializers(scene, canvasName) + ScenePart3DGeneration.Initializers(scene, "_view." + canvasName + "UserControl", true);
    }
}


