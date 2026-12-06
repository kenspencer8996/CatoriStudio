using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.Parts;
public partial class WorldPartsWindow : Window
{
    public WorldPartsWindowController Controller { get; }
    public WorldPartsWindow(ModelWorldSharpDXUC world, WorldModelInstance target)
    {
        InitializeComponent();
        Controller = new WorldPartsWindowController(this, world, target);
    }
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.RefreshCatalog);
    }
    private void Open_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.OpenCatalog);
    }
    private void Spawn_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Spawn);
    }
    private void Configure_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Configure);
    }
    private void Load_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.LoadPart);
    }
    private void Unload_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Unload);
    }
    private void Process_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Process);
    }
    private void Material_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Material);
    }
}
