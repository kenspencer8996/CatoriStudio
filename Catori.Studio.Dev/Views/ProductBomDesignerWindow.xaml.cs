using System.Windows;
namespace ViewDesignerTool.Views;
public partial class ProductBomDesignerWindow : Window
{
    public ProductBomDesignerWindowController Controller { get; }
    public ProductBomDesignerWindow()
    {
        InitializeComponent();
        Controller = new ProductBomDesignerWindowController(this);
    }
}
