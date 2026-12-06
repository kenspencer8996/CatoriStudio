using System.Windows;
using System.Windows.Controls;
namespace ModelDesignerSharpDX.InternalPaths;
public partial class ControlInternalPathActionEditorUC : UserControl
{
    public ControlInternalPathActionEditorController Controller { get; }
    public ControlInternalPathActionEditorUC()
    {
        InitializeComponent();
        Controller = new ControlInternalPathActionEditorController(this);
    }
    private void Scope_Changed(object sender, RoutedEventArgs e)
    {
        Controller?.Refresh();
    }
    private void AddEvent_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.AddEvent);
    }
    private void DeleteEvent_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.DeleteEvent);
    }
    private void AddFrame_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.AddFrame);
    }
    private void DeleteFrame_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.DeleteFrame);
    }
}
