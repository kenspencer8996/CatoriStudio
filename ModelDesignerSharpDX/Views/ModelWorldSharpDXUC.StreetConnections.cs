using System.Windows;
using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private void WorldConnectStreetPaths_Click(object sender, RoutedEventArgs e)
    {
        new WorldStreetPathConnectionsController(this).Connect();
    }
}
