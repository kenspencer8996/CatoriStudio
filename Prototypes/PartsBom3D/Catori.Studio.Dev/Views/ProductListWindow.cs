using Catori.Studio.Dev.Data.Data;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerTool.Views;

public sealed class ProductListWindow : Window
{
    private readonly ProductBomDesignerService _service;
    private readonly DataGrid _grid;
    public ProductListWindow(ProductBomDesignerService service)
    {
        _service=service; Title="Products";Width=800;Height=520;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var dock=new DockPanel { Margin=new Thickness(12) };
        var buttons=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10) };
        var add=new Button { Content="New Product",Padding=new Thickness(12,5,12,5) }; add.Click+=(_,_)=>Edit(new BomProduct());
        var edit=new Button { Content="Edit Selected",Padding=new Thickness(12,5,12,5),Margin=new Thickness(8,0,0,0) }; edit.Click+=(_,_)=> { if(_grid.SelectedItem is BomProduct p) Edit(p); };
        buttons.Children.Add(add);buttons.Children.Add(edit);DockPanel.SetDock(buttons,Dock.Top);dock.Children.Add(buttons);
        _grid=new DataGrid { IsReadOnly=true,AutoGenerateColumns=false,SelectionMode=DataGridSelectionMode.Single };
        _grid.Columns.Add(new DataGridTextColumn { Header="Name",Binding=new System.Windows.Data.Binding(nameof(BomProduct.ProductName)),Width=new DataGridLength(1,DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn { Header="Code",Binding=new System.Windows.Data.Binding(nameof(BomProduct.ProductCode)),Width=140 });
        _grid.Columns.Add(new DataGridTextColumn { Header="Type",Binding=new System.Windows.Data.Binding(nameof(BomProduct.ProductType)),Width=110 });
        _grid.Columns.Add(new DataGridTextColumn { Header="Root Part",Binding=new System.Windows.Data.Binding(nameof(BomProduct.PartName)),Width=180 });
        _grid.MouseDoubleClick+=(_,_)=> { if(_grid.SelectedItem is BomProduct p) Edit(p); }; dock.Children.Add(_grid);Content=dock;Reload();
    }
    private void Reload()=>_grid.ItemsSource=_service.GetProducts();
    private void Edit(BomProduct product)
    { var copy=new BomProduct { ProductId=product.ProductId,PartId=product.PartId,ProductName=product.ProductName,ProductCode=product.ProductCode,ProductType=product.ProductType,PartName=product.PartName };
      if(new ProductEditWindow(copy,_service){Owner=this}.ShowDialog()==true) Reload(); }
}
