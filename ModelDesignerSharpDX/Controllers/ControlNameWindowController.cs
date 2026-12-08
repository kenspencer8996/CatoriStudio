using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Controllers;
public sealed class ControlNameWindowController
{
    private readonly ControlNameWindow view;
    private readonly ModelWorldSharpDXUC world;
    private readonly WorldModelInstance model;
    public ControlNameWindowController(ControlNameWindow view, ModelWorldSharpDXUC world, WorldModelInstance model)
    {
        this.view = view;
        this.world = world;
        this.model = model;
        view.ControlNameInput.Text = model.Name;
    }
    public void Focus()
    {
        view.ControlNameInput.Focus();
        view.ControlNameInput.SelectAll();
    }
    public void Save()
    {
        try
        {
            WorldControlNaming.Rename(world, model, view.ControlNameInput.Text);
            view.DialogResult = true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
        {
            view.ControlNameValidation.Text = error.Message;
        }
    }
}
