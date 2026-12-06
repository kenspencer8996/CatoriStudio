using System.Windows;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class WorldInternalPathDefaultsController
{
    private readonly ModelWorldSharpDXUC world;
    public WorldInternalPathDefaultsController(ModelWorldSharpDXUC world)
    {
        this.world = world;
    }
    public void Restore()
    {
        try
        {
            var instance = world.Models.Selected ?? throw new InvalidOperationException("Select a control first.");
            if (MessageBox.Show(Window.GetWindow(world), "Replace this instance's complete internal definition with the current asset default?", "Restore Default Internal Path", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }
            world.Playback.Stop();
            ControlInternalPathDefaults.Restore(instance);
            world.WorldStatusText.Text = "Restored the complete default for " + instance.Name + ". Existing connected route snapshots remain unchanged; reinsert them to use this definition.";
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.IO.IOException or System.Text.Json.JsonException)
        {
            world.WorldStatusText.Text = error.Message;
        }
    }
}
