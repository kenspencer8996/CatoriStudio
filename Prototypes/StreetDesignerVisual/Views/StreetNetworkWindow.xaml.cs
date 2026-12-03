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
        Controller.Dispose();
        NetworkSurface.Dispose();
    }
    private void Arm_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ArmProperties.DataContext = ComponentArmList.SelectedItem;
    }
    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        Controller.Editing.Apply();
    }
    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        Controller.Editing.Duplicate();
    }
    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        Controller.Editing.Delete();
    }
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Delete && Keyboard.FocusedElement is not System.Windows.Controls.Primitives.TextBoxBase && Keyboard.FocusedElement is not System.Windows.Controls.DataGridCell && !ComponentPointsGrid.IsKeyboardFocusWithin)
        {
            Controller.Editing.Delete();
            e.Handled = true;
        }
    }
}
