using System.Windows;
using System.Windows.Input;
using Catori.Studio.Dev.Data.Data;
namespace ViewDesignerTool.Views;
public partial class PartListWindow : Window
{
    public PartListWindowController Controller { get; }
    public PartListWindow(ProductBomDesignerService service)
    {
        InitializeComponent();
        Controller = new PartListWindowController(this, service);
    }
    private void New_Click(object sender, RoutedEventArgs e)
    {
        Controller.New();
    }
    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        Controller.EditSelected();
    }
    private void Edit_DoubleClick(object sender, MouseButtonEventArgs e)
    {
        Controller.EditSelected();
    }
}
