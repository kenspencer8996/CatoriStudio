using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldStreetPathConnectionsController
{
    private readonly ModelWorldSharpDXUC view;
    public WorldStreetPathConnectionsController(ModelWorldSharpDXUC view)
    {
        this.view = view;
    }
    public void Connect()
    {
        try
        {
            view.CommitPathEdits();
            view.Playback.Stop();
            view.WorldStatusText.Text = WorldStreetPathConnections.Connect(view.Paths.Items.ToArray());
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            view.Diagnostics.Report(error, "Connect matching street paths");
        }
    }
}
