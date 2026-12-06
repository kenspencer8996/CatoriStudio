using System.Windows;
namespace Parts3D.Checks;
public partial class CheckWindow : Window
{
    public CheckWindowController Controller { get; }
    public CheckWindow()
    {
        InitializeComponent();
        Controller = new CheckWindowController(this);
    }
    private void Checks_Loaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(Controller.Run, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }
}
