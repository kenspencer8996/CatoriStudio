using Catori.Studio.Dev.Data.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ViewDesignerTool.Views;

public sealed class PartListWindow : Window
{
    private readonly ProductBomDesignerService _service;
    private readonly DataGrid _grid;
    public PartListWindow(ProductBomDesignerService service)
    {
        _service=service;Title="Parts";Width=850;Height=540;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var dock=new DockPanel { Margin=new Thickness(12) };
        var buttons=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10) };
        var add=new Button { Content="New Part",Padding=new Thickness(12,5,12,5) };add.Click+=(_,_)=>Edit(new BomPart());
        var edit=new Button { Content="Edit Selected",Padding=new Thickness(12,5,12,5),Margin=new Thickness(8,0,0,0) };edit.Click+=(_,_)=>{if(_grid.SelectedItem is BomPart p)Edit(p);};
        buttons.Children.Add(add);buttons.Children.Add(edit);DockPanel.SetDock(buttons,Dock.Top);dock.Children.Add(buttons);
        _grid=new DataGrid { IsReadOnly=true,AutoGenerateColumns=false,SelectionMode=DataGridSelectionMode.Single,RowHeight=54 };
        var imageFactory=new FrameworkElementFactory(typeof(Image));imageFactory.SetBinding(Image.SourceProperty,new Binding(nameof(BomPart.ImagePath)));imageFactory.SetValue(Image.WidthProperty,44d);imageFactory.SetValue(Image.HeightProperty,44d);imageFactory.SetValue(Image.StretchProperty,System.Windows.Media.Stretch.UniformToFill);
        _grid.Columns.Add(new DataGridTemplateColumn { Header="Image",CellTemplate=new DataTemplate { VisualTree=imageFactory },Width=64 });
        _grid.Columns.Add(new DataGridTextColumn { Header="Part Name",Binding=new Binding(nameof(BomPart.PartName)),Width=new DataGridLength(1,DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn { Header="Unit",Binding=new Binding(nameof(BomPart.UnitOfMeasure)),Width=100 });
        _grid.Columns.Add(new DataGridTextColumn { Header="Cost",Binding=new Binding(nameof(BomPart.CostPerUnit)){StringFormat="C"},Width=100 });
        _grid.MouseDoubleClick+=(_,_)=>{if(_grid.SelectedItem is BomPart p)Edit(p);};dock.Children.Add(_grid);Content=dock;Reload();
    }
    private void Reload()=>_grid.ItemsSource=_service.GetParts();
    private void Edit(BomPart part)
    {
        var copy=new BomPart { PartId=part.PartId,PartName=part.PartName,Description=part.Description,ImagePath=part.ImagePath,UnitOfMeasure=part.UnitOfMeasure,CostPerUnit=part.CostPerUnit };
        if(new PartEditWindow(copy,_service){Owner=this}.ShowDialog()==true)Reload();
    }
}
