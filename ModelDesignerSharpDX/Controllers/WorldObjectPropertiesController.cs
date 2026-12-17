using System.Windows;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldObjectPropertiesController
{
    private readonly ModelWorldSharpDXUC world;

    public WorldObjectPropertiesController(ModelWorldSharpDXUC world)
    {
        this.world = world;
    }

    public SceneObjectProperties? SelectedProperties
    {
        get
        {
            if (world.Models.Selected is not { } model)
            {
                return null;
            }
            return new SceneObjectProperties(model.Name, new Point3D(model.X, model.Y, model.Z),
                world.Models.GetControl(model.InstanceId).WorldBounds, model.ParentInstanceId != Guid.Empty);
        }
    }

    public void Show()
    {
        if (SelectedProperties is not { } properties)
        {
            return;
        }
        var dialog = new SceneObjectPropertiesWindow(properties) { Owner = Window.GetWindow(world) };
        dialog.ShowDialog();
    }
}
