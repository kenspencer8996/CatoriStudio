using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.InternalPaths;
public partial class ControlInternalPathEditorUC : UserControl, IDisposable
{
    public ControlInternalPathEditorController Controller { get; }
    public ModelWorldSharpDXUC PreviewWorld => PreviewSurface;
    public ControlInternalPathSequenceEditorUC SequenceEditor => InternalSequenceEditor;
    public ControlInternalPathEditorUC()
    {
        InitializeComponent();
        Controller = new ControlInternalPathEditorController(this);
    }
    private void AddPath_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(() => Controller.AddPath());
    }
    private void EditPaths_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(PreviewSurface.OpenPathsPanel);
    }
    private void DeletePath_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.DeletePath);
    }
    private void Fit_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(PreviewSurface.FitWorld);
    }
    private void Action_Changed(object sender, SelectionChangedEventArgs e)
    {
        Controller?.ChooseAction();
    }
    private void TestAction_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(() => Controller.ExecuteAction(InternalControlActionInput.Text));
    }
    public void Dispose()
    {
        Controller.Dispose();
        PreviewSurface.Dispose();
    }
}
