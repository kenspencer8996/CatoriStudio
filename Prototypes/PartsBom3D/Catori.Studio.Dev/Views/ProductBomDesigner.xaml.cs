using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace ViewDesignerTool.Views;
public partial class ProductBomDesigner : UserControl
{
    public ProductBomDesignerController Controller { get; }
    public ProductBomDesigner() : this(new Catori.Studio.Dev.Data.Data.ProductBomDesignerService(), new Catori.Studio.Dev.Data.Data.Part3DAssetStore(Catori.Studio.Dev.Data.SqlHelper.GetDatabasePath()))
    {
    }
    public ProductBomDesigner(Catori.Studio.Dev.Data.Data.ProductBomDesignerService service, Catori.Studio.Dev.Data.Data.Part3DAssetStore store)
    {
        InitializeComponent();
        Controller = new ProductBomDesignerController(this, service, store);
    }
    private void PartCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        Controller?.Run(Controller.SelectRoot);
    }
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Reload);
    }
    private void EditRoot_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.EditRoot);
    }
    private void Export_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Export);
    }
    private void Quantity_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.SaveQuantity);
    }
    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.Remove);
    }
    private void OpenChild_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.OpenChild);
    }
    private void PaletteList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        Controller.DragPalette(e);
    }
    private void DesignerCanvas_DragOver(object sender, DragEventArgs e)
    {
        Controller.DragOver(e);
    }
    private void DesignerCanvas_Drop(object sender, DragEventArgs e)
    {
        Controller.Run(() => Controller.Drop(e));
    }
    private void Part_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        Controller.Run(() => Controller.BeginMove((FrameworkElement)sender, e));
    }
    private void DesignerCanvas_MouseMove(object sender, MouseEventArgs e)
    {
        Controller.Move(e);
    }
    private void DesignerCanvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        Controller.Run(Controller.EndMove);
    }
    private void AddOccurrence_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.AddOccurrence);
    }
    private void DeleteOccurrence_Click(object sender, RoutedEventArgs e)
    {
        Controller.DeleteOccurrence();
    }
    private void SaveAssembly_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.SaveAssembly);
    }
    private void PreviewAssembly_Click(object sender, RoutedEventArgs e)
    {
        Controller.Run(Controller.PreviewAssembly);
    }
    private void BomDesigner_Unloaded(object sender, RoutedEventArgs e)
    {
        Controller.EndCapture();
        BomAssemblyPreview.Dispose();
    }
}
