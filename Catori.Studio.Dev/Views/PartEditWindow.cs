using Catori.Studio.Dev.Data.Data;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerTool.Views;

public sealed class PartEditWindow : Window
{
    private readonly BomPart _part;private readonly ProductBomDesignerService _service;
    private readonly TextBox _name=new(),_description=new(),_image=new(),_unit=new(),_cost=new();
    public PartEditWindow(BomPart part,ProductBomDesignerService service)
    {
        _part=part;_service=service;Title=part.PartId==0?"New Part":"Edit Part";Width=560;Height=410;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;
        var grid=new Grid { Margin=new Thickness(18) };for(int i=0;i<7;i++)grid.RowDefinitions.Add(new RowDefinition { Height=GridLength.Auto });grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(120) });grid.ColumnDefinitions.Add(new ColumnDefinition());
        Add(grid,"Part name",_name,0);Add(grid,"Description",_description,1);
        var imagePanel=new DockPanel();var browse=new Button { Content="Browse...",Margin=new Thickness(8,5,0,5),Padding=new Thickness(8,3,8,3) };browse.Click+=Browse_Click;DockPanel.SetDock(browse,Dock.Right);imagePanel.Children.Add(browse);imagePanel.Children.Add(_image);Add(grid,"Thumbnail image",imagePanel,2);
        Add(grid,"Unit of measure",_unit,3);Add(grid,"Cost per unit",_cost,4);
        var preview=new Image { Width=64,Height=64,Stretch=System.Windows.Media.Stretch.UniformToFill,HorizontalAlignment=HorizontalAlignment.Left };preview.SetBinding(Image.SourceProperty,new System.Windows.Data.Binding("Text"){Source=_image});Add(grid,"Preview",preview,5);
        var save=new Button { Content="Save",Width=90,Padding=new Thickness(10,5,10,5),HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0) };save.Click+=Save_Click;Grid.SetRow(save,6);Grid.SetColumn(save,1);grid.Children.Add(save);Content=grid;
        _name.Text=part.PartName;_description.Text=part.Description;_image.Text=part.ImagePath??string.Empty;_unit.Text=part.UnitOfMeasure;_cost.Text=part.CostPerUnit.ToString();
    }
    private static void Add(Grid g,string label,FrameworkElement control,int row){var l=new TextBlock { Text=label+":",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,7,8,7) };Grid.SetRow(l,row);g.Children.Add(l);control.Margin=new Thickness(0,5,0,5);Grid.SetRow(control,row);Grid.SetColumn(control,1);g.Children.Add(control);}
    private void Browse_Click(object sender,RoutedEventArgs e){var dialog=new OpenFileDialog { Filter="Image files|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp|All files|*.*" };if(dialog.ShowDialog(this)==true)_image.Text=dialog.FileName;}
    private void Save_Click(object sender,RoutedEventArgs e)
    {
        if(string.IsNullOrWhiteSpace(_name.Text)||string.IsNullOrWhiteSpace(_unit.Text)||!decimal.TryParse(_cost.Text,out var cost)||cost<0){StudioMessageBox.Show("Enter a part name, unit, and non-negative cost.");return;}
        _part.PartName=_name.Text.Trim();_part.Description=_description.Text.Trim();_part.ImagePath=string.IsNullOrWhiteSpace(_image.Text)?null:_image.Text.Trim();_part.UnitOfMeasure=_unit.Text.Trim();_part.CostPerUnit=cost;
        try{_service.SavePart(_part);DialogResult=true;}catch(Exception ex){StudioMessageBox.Show(ex.Message,"Save Part",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
}
