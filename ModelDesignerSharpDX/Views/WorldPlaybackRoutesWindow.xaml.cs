using System.Windows;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Views;

public partial class WorldPlaybackRoutesWindow : Window
{
    public WorldPlaybackRoutesController Controller { get; }

    public WorldPlaybackRoutesWindow(IReadOnlyList<WorldPlaybackRouteChoice> choices)
    {
        InitializeComponent();
        Controller = new WorldPlaybackRoutesController(this, choices);
        DataContext = Controller;
    }

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        Controller.Start();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Controller.Cancel();
    }
}
