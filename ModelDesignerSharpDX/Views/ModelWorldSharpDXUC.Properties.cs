using System.Windows;
using ModelDesignerSharpDX.Controllers;

namespace ModelDesignerSharpDX.Views;

public partial class ModelWorldSharpDXUC
{
    private void WorldProperties_Click(object sender, RoutedEventArgs e)
    {
        new WorldObjectPropertiesController(this).Show();
    }
}
