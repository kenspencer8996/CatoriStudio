using Catori.Studio.Dev.Data.Data;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace ViewDesignerTool.Views;

public sealed class StudioViewComponentEditWindow : Window
{
    private readonly StudioViewComponentModel _component;
    private readonly StudioViewComponentService _service;
    private readonly TextBox _name=new(),_image=new(),_description=new(),_width=new(),_height=new();
    public StudioViewComponentEditWindow(StudioViewComponentModel component,StudioViewComponentService service)
    {
        _component=component;_service=service;Title=component.StudioLayoutComponentId==0?"New Studio Layout Component":"Edit Studio Layout Component";
        Width=620;Height=500;MinWidth=620;MinHeight=500;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var grid=new Grid { Margin=new Thickness(18) };
        for(int i=0;i<7;i++)grid.RowDefinitions.Add(new RowDefinition { Height=i==2?new GridLength(1,GridUnitType.Star):GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(130) });grid.ColumnDefinitions.Add(new ColumnDefinition());
        Add(grid,"Name",_name,0);
        var imagePanel=new DockPanel();var browse=new Button { Content="Browse...",Margin=new Thickness(8,5,0,5),Padding=new Thickness(8,3,8,3) };
        browse.Click+=Browse_Click;DockPanel.SetDock(browse,Dock.Right);imagePanel.Children.Add(browse);imagePanel.Children.Add(_image);Add(grid,"Image path",imagePanel,1);
        _description.AcceptsReturn=true;_description.TextWrapping=TextWrapping.Wrap;_description.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;Add(grid,"Description",_description,2);
        Add(grid,"Initial width",_width,3);Add(grid,"Initial height",_height,4);
        var preview=new Image { Width=90,Height=90,Stretch=System.Windows.Media.Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Left };
        preview.SetBinding(Image.SourceProperty,new System.Windows.Data.Binding("Text") { Source=_image });Add(grid,"Preview",preview,5);
        var save=new Button { Content="Save",Width=90,Padding=new Thickness(10,5,10,5),HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0),IsDefault=true };
        save.Click+=Save_Click;Grid.SetRow(save,6);Grid.SetColumn(save,1);grid.Children.Add(save);Content=grid;
        _name.Text=component.Name;_image.Text=component.ImagePath;_description.Text=component.Description;
        _width.Text=component.InitialWidth.ToString();_height.Text=component.InitialHeight.ToString();
    }
    private static void Add(Grid grid,string label,FrameworkElement control,int row)
    {var text=new TextBlock { Text=label+":",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,7,8,7) };Grid.SetRow(text,row);grid.Children.Add(text);control.Margin=new Thickness(0,5,0,5);Grid.SetRow(control,row);Grid.SetColumn(control,1);grid.Children.Add(control);}
    private void Browse_Click(object sender,RoutedEventArgs e)
    {var dialog=new OpenFileDialog { Filter="Image files|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp|All files|*.*" };if(dialog.ShowDialog(this)==true)_image.Text=dialog.FileName;}
    private void Save_Click(object sender,RoutedEventArgs e)
    {
        if(!double.TryParse(_width.Text,out double width)||!double.TryParse(_height.Text,out double height)||width<=0||height<=0)
        {StudioMessageBox.Show(this,"Enter an initial width and height greater than zero.","Studio Layout Component");return;}
        _component.Name=_name.Text;_component.ImagePath=_image.Text;_component.Description=_description.Text;_component.InitialWidth=width;_component.InitialHeight=height;
        try{_service.Save(_component);DialogResult=true;}catch(Exception ex){StudioMessageBox.Show(this,ex.Message,"Save Studio Layout Component",MessageBoxButton.OK,MessageBoxImage.Error);}
    }
}
