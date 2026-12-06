using System.Windows;
using System.Windows.Controls;
using ModelDesignerSharpDX.Views;
namespace ModelDesignerSharpDX.InternalPaths;
public partial class ControlInternalPathEditorUC : UserControl, IDisposable
{
    public ControlInternalPathEditorController Controller { get; }
    public ControlInternalPathFileController Files { get; }
    public ControlInternalPathTestUC TestPlayer => InternalTestPlayer;
    public ModelWorldSharpDXUC PreviewWorld => PreviewSurface;
    public ControlInternalPathSequenceEditorUC SequenceEditor => InternalSequenceEditor;
    public ControlInternalPathEditorUC()
    {
        InitializeComponent();
        Controller = new ControlInternalPathEditorController(this);
        Files = new ControlInternalPathFileController(this);
        InternalTestPlayer.Controller.Bind(this);
    }
    private void SaveAssetDefault_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.SaveAssetDefault);
    }
    private void RestoreAssetDefault_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.RestoreAssetDefault);
    }
    private void OpenDefinition_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Files.Open);
    }
    private void SaveDefinition_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(() => Files.Save(false));
    }
    private void SaveDefinitionAs_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(() => Files.Save(true));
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
        InternalTestPlayer.Controller.Dispose();
        Controller.Dispose();
        PreviewSurface.Dispose();
    }
}
