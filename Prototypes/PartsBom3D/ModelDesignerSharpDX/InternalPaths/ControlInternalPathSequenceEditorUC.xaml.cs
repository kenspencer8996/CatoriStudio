using System.Windows;
using System.Windows.Controls;
namespace ModelDesignerSharpDX.InternalPaths;
public partial class ControlInternalPathSequenceEditorUC : UserControl
{
    public ControlInternalPathSequenceEditorController Controller { get; }
    public ControlInternalPathSequenceEditorUC()
    {
        InitializeComponent();
        Controller = new ControlInternalPathSequenceEditorController(this);
    }
    private void Sequence_Changed(object sender, SelectionChangedEventArgs e)
    {
        Controller?.Select();
    }
    private void Connections_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.DesignateConnections);
    }
    private void Step_Changed(object sender, SelectionChangedEventArgs e)
    {
        Controller?.RefreshActions();
    }
    private void AddSequence_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.AddSequence);
    }
    private void DeleteSequence_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.DeleteSequence);
    }
    private void AddMovement_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.AddMovement);
    }
    private void AddPause_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.AddPause);
    }
    private void DeleteStep_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.DeleteStep);
    }
    private void MoveEarlier_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(() => Controller.MoveStep(-1));
    }
    private void MoveLater_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(() => Controller.MoveStep(1));
    }
    private void Validate_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Validate);
    }
}
