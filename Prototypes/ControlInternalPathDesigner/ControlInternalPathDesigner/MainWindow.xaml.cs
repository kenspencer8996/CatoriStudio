using System.Windows;
namespace ControlInternalPathDesigner;
public partial class MainWindow : Window
{
    public MainWindowController Controller { get; }
    public MainWindow()
    {
        InitializeComponent();
        Controller = new MainWindowController(this);
    }
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        Controller.Load();
    }
    private void LoadControl_Click(object sender, RoutedEventArgs e)
    {
        Controller.LoadControl();
    }
    private void BrowseAsset_Click(object sender, RoutedEventArgs e)
    {
        Controller.BrowseAsset();
    }
    private void Window_Closed(object? sender, EventArgs e)
    {
        Controller.Dispose();
    }
}
