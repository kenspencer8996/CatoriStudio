using Catori.Studio.Dev.Data.Data;
namespace ViewDesignerTool.Views;
public sealed class PartListWindowController
{
    private readonly PartListWindow view;
    private readonly ProductBomDesignerService service;
    public PartListWindowController(PartListWindow view, ProductBomDesignerService service)
    {
        this.view = view;
        this.service = service;
        Reload();
    }
    private void Reload()
    {
        view.CatalogPartsGrid.ItemsSource = service.GetParts();
    }
    public void New()
    {
        Edit(new BomPart());
    }
    public void EditSelected()
    {
        if (view.CatalogPartsGrid.SelectedItem is BomPart part)
        {
            Edit(new BomPart { PartId = part.PartId, PartKey = part.PartKey, PartName = part.PartName, Description = part.Description, ImagePath = part.ImagePath, UnitOfMeasure = part.UnitOfMeasure, CostPerUnit = part.CostPerUnit, IsMeasured = part.IsMeasured, Visual3DJson = part.Visual3DJson, Assembly3DJson = part.Assembly3DJson });
        }
    }
    private void Edit(BomPart part)
    {
        if (new PartEditWindow(part, service) { Owner = view }.ShowDialog() == true)
        {
            Reload();
        }
    }
}
