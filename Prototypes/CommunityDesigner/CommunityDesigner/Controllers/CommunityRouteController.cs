using ModelDesignerSharpDX.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class CommunityRouteController
{
    private readonly CommunityDesignerWindow view;
    public CommunityRouteController(CommunityDesignerWindow view)
    {
        this.view = view;
    }
    public bool AddAll(bool openEditor = true)
    {
        try
        {
            var world = view.CommunitySurface;
            world.Playback.Stop();
            var streets = world.Models.Items.Where(m => StreetDocument.IsStreet(m.ModelPath)).ToArray();
            foreach (var street in streets)
            {
                world.Streets.Regenerate(street, false);
            }
            int connected = view.Controller.Connections.ConnectAligned();
            view.Controller.Connections.RefreshRoutes();
            view.Controller.Hints.Refresh();
            if (openEditor && streets.Length > 0)
            {
                world.OpenPathsPanel();
            }
            view.CommunityStatus.Text = $"Paths added/updated on {streets.Length} street components; {connected} new endpoint connections. Edited paths and keyframes preserved. Matching road ends connect automatically; gaps and incompatible ends remain free.";
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
        {
            view.CommunityStatus.Text = error.Message;
            return false;
        }
    }
}
