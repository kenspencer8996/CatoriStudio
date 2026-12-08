using System.Windows;
namespace ViewDesignerTool.Controllers;
public sealed class StreetNetworkLauncherController
{
    private readonly Window owner;
    public StreetNetworkLauncherController(Window owner)
    {
        this.owner = owner;
    }
    public void Open()
    {
        new StreetDesignerVisual.Views.StreetNetworkWindow { Owner = owner }.Show();
    }
}
