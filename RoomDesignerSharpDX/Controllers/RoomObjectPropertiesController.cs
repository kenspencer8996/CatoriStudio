using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
using RoomDesignerSharpDX.Views;

namespace RoomDesignerSharpDX.Controllers;

public sealed class RoomObjectPropertiesController
{
    private readonly StudioRoomSharpDXUC scene;

    public RoomObjectPropertiesController(StudioRoomSharpDXUC scene)
    {
        this.scene = scene;
    }

    public SceneObjectProperties? SelectedProperties
    {
        get
        {
            if (scene.Components.Selected is { } component)
            {
                return new SceneObjectProperties(component.Name, new Point3D(component.X, component.Y, component.Z),
                    scene.Components.GetControl(component.Id).WorldBounds, component.ParentId is not null);
            }
            if (scene.Models.Selected is { } model)
            {
                return new SceneObjectProperties(model.Name, new Point3D(model.X, model.Y, model.Z),
                    scene.Models.GetControl(model.Id).MotionBounds, false);
            }
            if (scene.Editor.SelectedModel is { } room)
            {
                return new SceneObjectProperties(room.Name, scene.Editor.SelectedPosition, scene.Editor.SelectedBounds, false);
            }
            return null;
        }
    }

    public void Show()
    {
        if (SelectedProperties is not { } properties)
        {
            return;
        }
        var dialog = new SceneObjectPropertiesWindow(properties) { Owner = Window.GetWindow(scene) };
        dialog.ShowDialog();
    }
}
