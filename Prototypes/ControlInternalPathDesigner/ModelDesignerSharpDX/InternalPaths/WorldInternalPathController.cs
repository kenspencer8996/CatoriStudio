using System.Windows;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class WorldInternalPathController : IDisposable
{
    private readonly ModelWorldSharpDXUC world;
    private bool refreshing;
    public WorldInternalPathController(ModelWorldSharpDXUC world)
    {
        this.world = world;
        world.Models.TransformChanged += Refresh;
    }
    public void Open()
    {
        try
        {
            var owner = world.Models.Selected ?? throw new InvalidOperationException("Select a control first.");
            var designer = new ControlInternalPathDesignerWindow(world, owner, world.SelectedWorldPath) { Owner = Window.GetWindow(world) };
            designer.ShowDialog();
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.Text.Json.JsonException)
        {
            world.WorldStatusText.Text = error.Message;
        }
    }
    public void Refresh()
    {
        if (refreshing)
        {
            return;
        }
        refreshing = true;
        try
        {
            WorldPathProgram.RefreshConnections(world.Models, world.Paths.Items.Where(path => (path.StartConnection is null || world.Models.Items.Any(item => item.InstanceId == path.StartConnection.ControlInstanceId)) && (path.EndConnection is null || world.Models.Items.Any(item => item.InstanceId == path.EndConnection.ControlInstanceId))));
        }
        finally
        {
            refreshing = false;
        }
    }
    public void Dispose()
    {
        world.Models.TransformChanged -= Refresh;
    }
}
