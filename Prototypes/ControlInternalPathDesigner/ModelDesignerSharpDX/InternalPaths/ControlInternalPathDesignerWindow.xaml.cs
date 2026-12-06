using System.Windows;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.InternalPaths;
public partial class ControlInternalPathDesignerWindow : Window
{
    public ControlInternalPathDesignerWindowController Controller { get; }
    public ControlInternalPathDesignerWindow(ModelWorldSharpDXUC world, WorldModelInstance owner, WorldPathDefinition? path)
    {
        InitializeComponent();
        Controller = new ControlInternalPathDesignerWindowController(this, world, owner, path);
    }
    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Apply);
    }
    private void Insert_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Insert);
    }
    private void Designer_Closed(object? sender, EventArgs e)
    {
        HostedInternalPathEditor.Dispose();
    }
}
