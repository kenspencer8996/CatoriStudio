using Catori.Studio.Dev.Data.Entities;
using System.Security;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class SceneBackgroundGenerator
{
    public static string Render(ViewSceneEntity scene, string canvasName)
    {
        if (string.IsNullOrWhiteSpace(scene.UserControlXamlPath))
        {
            return CodeGeneratorBase.RenderTemplate("SceneImageBackground",
                ("CanvasName", canvasName), ("ImagePath", SecurityElement.Escape(scene.BackgroundImagePath) ?? string.Empty));
        }
        var source = SceneUserControlSource.Read(scene.UserControlXamlPath);
        if (source.IsModelBackground)
        {
            ModelDesignerSharpDX.Services.ModelBackground.ValidatePath(scene.SceneModelPath);
        }
        bool nativeRoom = source.IsRoom;
        string rendered = CodeGeneratorBase.RenderTemplate("SceneUserControlBackground",
            ("CanvasName", canvasName), ("ControlType", nativeRoom ? "StudioRoomSharpDXUC" : source.ClassName),
            ("ControlNamespace", nativeRoom ? "RoomDesignerSharpDX.Views" : source.Namespace), ("ControlAssembly", SecurityElement.Escape(nativeRoom ? "RoomDesignerSharpDX" : source.AssemblyName)!));
        if (source.IsSharpDX
            && (!string.IsNullOrWhiteSpace(scene.SceneModelPath) || !string.IsNullOrWhiteSpace(scene.Scene3DJson)))
        {
            var root = XElement.Parse("<Root xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" + rendered + "</Root>");
            var control = root.Elements().Single();
            control.SetAttributeValue("ModelPath", ModelDesignerSharpDX.Services.BuildingDocument.IsBuilding(scene.SceneModelPath)
                ? ModelDesignerSharpDX.Services.BuildingDocument.Encode(ModelDesignerSharpDX.Services.BuildingDocument.Read(scene.SceneModelPath)) : scene.SceneModelPath);
            control.SetAttributeValue("SourceYUp", scene.SceneModelYUp);
            if (!string.IsNullOrWhiteSpace(scene.Scene3DJson))
            {
                control.SetAttributeValue("SceneDefinitionJson", "{}" + ModelDesignerSharpDX.Services.ModelSceneDocument.RoomOnly(scene.Scene3DJson));
            }
            rendered = control.ToString(SaveOptions.DisableFormatting) + Environment.NewLine;
        }
        return rendered;
    }
}

