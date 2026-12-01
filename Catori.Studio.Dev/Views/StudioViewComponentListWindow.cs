using Catori.Studio.Dev.Data.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace ViewDesignerTool.Views;

public sealed class StudioViewComponentListWindow : Window
{
    private readonly StudioViewComponentService _service;private readonly DataGrid _grid;
    public StudioViewComponentListWindow(StudioViewComponentService service)
    {
        _service=service;Title="Studio Layout Components";Width=950;Height=580;MinWidth=750;MinHeight=450;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var dock=new DockPanel { Margin=new Thickness(12) };var buttons=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,10) };
        var add=MakeButton("New Component");add.Click+=(_,_)=>Edit(new StudioViewComponentModel());
        var edit=MakeButton("Edit Selected");edit.Margin=new Thickness(8,0,0,0);edit.Click+=(_,_)=>{if(_grid.SelectedItem is StudioViewComponentModel component)Edit(component);};
        var delete=MakeButton("Delete Selected");delete.Margin=new Thickness(8,0,0,0);delete.Click+=Delete_Click;
        buttons.Children.Add(add);buttons.Children.Add(edit);buttons.Children.Add(delete);DockPanel.SetDock(buttons,Dock.Top);dock.Children.Add(buttons);
        _grid=new DataGrid { IsReadOnly=true,AutoGenerateColumns=false,SelectionMode=DataGridSelectionMode.Single,RowHeight=64 };
        var imageFactory=new FrameworkElementFactory(typeof(Image));imageFactory.SetBinding(Image.SourceProperty,new Binding(nameof(StudioViewComponentModel.ImagePath)));imageFactory.SetValue(Image.WidthProperty,54d);imageFactory.SetValue(Image.HeightProperty,54d);imageFactory.SetValue(Image.StretchProperty,System.Windows.Media.Stretch.Uniform);
        _grid.Columns.Add(new DataGridTemplateColumn { Header="Image",CellTemplate=new DataTemplate { VisualTree=imageFactory },Width=74 });
        _grid.Columns.Add(new DataGridTextColumn { Header="Name",Binding=new Binding(nameof(StudioViewComponentModel.Name)),Width=180 });
        _grid.Columns.Add(new DataGridTextColumn { Header="Description",Binding=new Binding(nameof(StudioViewComponentModel.Description)),Width=new DataGridLength(1,DataGridLengthUnitType.Star) });
        _grid.Columns.Add(new DataGridTextColumn { Header="Initial size",Binding=new Binding(nameof(StudioViewComponentModel.SizeText)),Width=130 });
        _grid.MouseDoubleClick+=(_,_)=>{if(_grid.SelectedItem is StudioViewComponentModel component)Edit(component);};dock.Children.Add(_grid);Content=dock;Reload();
    }
    private static Button MakeButton(string text)=>new() { Content=text,Padding=new Thickness(12,5,12,5) };
    private void Reload()=>_grid.ItemsSource=_service.GetAll();
    private void Edit(StudioViewComponentModel component)
    {
        var copy=new StudioViewComponentModel { StudioLayoutComponentId=component.StudioLayoutComponentId,Name=component.Name,ImagePath=component.ImagePath,Description=component.Description,InitialWidth=component.InitialWidth,InitialHeight=component.InitialHeight };
        if(new StudioViewComponentEditWindow(copy,_service) { Owner=this }.ShowDialog()==true)Reload();
    }
    private void Delete_Click(object sender,RoutedEventArgs e)
    {
        if(_grid.SelectedItem is not StudioViewComponentModel component)return;
        if(StudioMessageBox.Show(this,$"Delete component '{component.Name}'?\n\nExisting layout items already created from it will not be removed.","Delete Studio Layout Component",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        _service.Delete(component.StudioLayoutComponentId);Reload();
    }
}
