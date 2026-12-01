using Catori.Studio.Dev.Data.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerTool.Views;
public sealed class ProductEditWindow : Window
{
    private readonly BomProduct _product; private readonly ProductBomDesignerService _service;
    private readonly TextBox _name=new(),_code=new(); private readonly ComboBox _type=new(),_part=new();
    public ProductEditWindow(BomProduct product,ProductBomDesignerService service)
    {
        _product=product;_service=service;Title=product.ProductId==0?"New Product":"Edit Product";Width=430;Height=350;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;
        var grid=new Grid { Margin=new Thickness(18) }; for(int i=0;i<5;i++)grid.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto }); grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(120) });grid.ColumnDefinitions.Add(new ColumnDefinition());
        Add(grid,"Name",_name,0);Add(grid,"Code",_code,1);_type.ItemsSource=new[]{"Finished","Component"};Add(grid,"Type",_type,2);_part.ItemsSource=_service.GetParts();_part.DisplayMemberPath=nameof(BomPart.PartName);_part.SelectedValuePath=nameof(BomPart.PartId);Add(grid,"Root part",_part,3);
        var save=new Button { Content="Save",Width=90,Padding=new Thickness(10,5,10,5),HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0) };save.Click+=Save_Click;Grid.SetRow(save,4);Grid.SetColumn(save,1);grid.Children.Add(save);Content=grid;
        _name.Text=product.ProductName;_code.Text=product.ProductCode;_type.SelectedItem=product.ProductType;_part.SelectedValue=product.PartId;
    }
    private static void Add(Grid g,string label,Control control,int row)
    { var l=new TextBlock { Text=label+":",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,7,8,7) };Grid.SetRow(l,row);g.Children.Add(l);control.Margin=new Thickness(0,5,0,5);Grid.SetRow(control,row);Grid.SetColumn(control,1);g.Children.Add(control); }
    private void Save_Click(object sender,RoutedEventArgs e)
    {
        if(string.IsNullOrWhiteSpace(_name.Text)||string.IsNullOrWhiteSpace(_code.Text)||_type.SelectedItem==null||_part.SelectedValue is not int partId)
        { StudioMessageBox.Show("Enter a name, unique code, type, and root part.");return; }
        _product.ProductName=_name.Text.Trim();_product.ProductCode=_code.Text.Trim();_product.ProductType=(string)_type.SelectedItem;_product.PartId=partId;
        try {_service.SaveProduct(_product);DialogResult=true;} catch(Exception ex){StudioMessageBox.Show(ex.Message,"Save Product",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
}
