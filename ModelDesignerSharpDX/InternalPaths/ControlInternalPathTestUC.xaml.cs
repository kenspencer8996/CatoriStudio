using System.Windows;
using System.Windows.Controls;
namespace ModelDesignerSharpDX.InternalPaths;
public partial class ControlInternalPathTestUC : UserControl
{
    public ControlInternalPathTestController Controller { get; }
    public ControlInternalPathTestUC()
    {
        InitializeComponent();
        Controller = new ControlInternalPathTestController(this);
    }
    private void Play_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Play);
    }
    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Pause);
    }
    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Stop);
    }
    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Restart);
    }
    private void Advance_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Advance);
    }
    private void Sample_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.ChooseSample);
    }
}
