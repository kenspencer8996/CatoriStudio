using System.Windows;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Views;
public partial class ControlNameWindow : Window
{
    public ControlNameWindowController Controller { get; }
    public ControlNameWindow(ModelWorldSharpDXUC world, WorldModelInstance model)
    {
        InitializeComponent();
        Controller = new ControlNameWindowController(this, world, model);
    }
    private void NameWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Controller.Focus();
    }
    private void SaveName_Click(object sender, RoutedEventArgs e)
    {
        Controller.Save();
    }

    private void ControlNameInput_LostFocus(object sender, RoutedEventArgs e)
    {
        ControlNameInput.Text = ControlNameInput.Text.Replace(" ", "_");
    }
}
