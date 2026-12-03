using System.Windows;
using System.Windows.Input;
using StreetDesignerVisual.Controllers;
namespace StreetDesignerVisual.Views;
public partial class StreetNetworkWindow : Window
{
    public StreetNetworkController Controller { get; }
    public StreetNetworkWindow()
    {
        InitializeComponent();
        Controller = new StreetNetworkController(this);
    }
    private void Toolbox_MouseDown(object sender, MouseButtonEventArgs e)
    {
        Controller.BeginToolboxDrag(e.GetPosition(this));
    }
    private void Toolbox_MouseMove(object sender, MouseEventArgs e)
    {
        Controller.DragToolbox(sender, e);
    }
    private void Surface_DragOver(object sender, DragEventArgs e)
    {
        Controller.DragOver(e);
    }
    private void Surface_Drop(object sender, DragEventArgs e)
    {
        Controller.Drop(e);
    }
    private void Window_Closed(object? sender, EventArgs e)
    {
        NetworkSurface.Dispose();
    }
}
