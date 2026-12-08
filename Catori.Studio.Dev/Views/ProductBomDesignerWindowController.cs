namespace ViewDesignerTool.Views;
public sealed class ProductBomDesignerWindowController
{
    public ProductBomDesigner ControllerView { get; }
    public ProductBomDesignerWindowController(ProductBomDesignerWindow view)
    {
        ControllerView = view.HostedBomDesigner;
    }
}
