using System.Windows;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class WorldControlNameController
{
    private readonly ModelWorldSharpDXUC world;
    public WorldControlNameController(ModelWorldSharpDXUC world)
    {
        this.world = world;
    }
    public void Open()
    {
        if (!world.IsEditing || world.Models.Selected is not { } model)
        {
            return;
        }
        var dialog = new ControlNameWindow(world, model) { Owner = Window.GetWindow(world) };
        if (dialog.ShowDialog() == true)
        {
            world.WorldStatusText.Text = "Control named " + model.Name;
        }
    }
}
