using System.Windows;
using Catori.Studio.Dev.Data.Data;
namespace ViewDesignerTool.Views;
public partial class PartEditWindow : Window
{
    public PartEditWindowController Controller { get; }
    public PartEditWindow(BomPart part, ProductBomDesignerService service)
    {
        InitializeComponent();
        Controller = new PartEditWindowController(this, part, service);
    }
    private void Thumbnail_Click(object sender, RoutedEventArgs e)
    {
        Controller.BrowseThumbnail();
    }
    private void Model_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.BrowseModel);
    }
    private void Preview_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Preview);
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Save);
    }
    private void PartEditor_Closed(object? sender, EventArgs e)
    {
        PartVisualPreview.Dispose();
    }
}
