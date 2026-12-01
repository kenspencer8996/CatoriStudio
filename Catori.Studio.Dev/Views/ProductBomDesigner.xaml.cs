using Catori.Studio.Dev.Data.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ViewDesignerTool.Views;

public partial class ProductBomDesigner : UserControl
{
    private const string DragFormat="CatoriStudio.BomPart";
    private readonly ProductBomDesignerService _service;
    private List<BomPart> _parts=[];
    private BomPart? _root;
    private BomDesignerItem? _movingItem;
    private Border? _movingNode;
    private Point _moveOffset;

    public ProductBomDesigner()
    {
        InitializeComponent();
        _service=new ProductBomDesignerService();
        ReloadParts();}

    private void ReloadParts(int? selectId=null)
    {
        int? currentId=selectId??(PartCombo.SelectedItem as BomPart)?.PartId;
        _parts=_service.GetParts();PartCombo.ItemsSource=_parts;PaletteList.ItemsSource=_parts;
        PartCombo.SelectedItem=_parts.FirstOrDefault(p=>p.PartId==currentId)??_parts.FirstOrDefault();
    }
    private void PartCombo_SelectionChanged(object sender,SelectionChangedEventArgs e){_root=PartCombo.SelectedItem as BomPart;Render();}

    private void Render()
    {
        DesignerCanvas.Children.Clear();
        if(_root==null){SelectedInfo.Text="Select a root part to begin.";return;}
        SelectedInfo.Text=$"{_root.UnitOfMeasure} • {_root.CostPerUnit:C}";
        var rootNode=CreateNode(_root.PartName,_root.Description,_root.ImagePath,null,true);
        Canvas.SetLeft(rootNode,510);Canvas.SetTop(rootNode,35);Panel.SetZIndex(rootNode,2);DesignerCanvas.Children.Add(rootNode);
        foreach(var item in _service.GetBom(_root.PartId))
        {
            DesignerCanvas.Children.Add(new Line { X1=600,Y1=125,X2=item.X+80,Y2=item.Y,Stroke=Brushes.SlateGray,StrokeThickness=2,Tag=item });
            var part=_parts.FirstOrDefault(p=>p.PartId==item.ChildPartId);
            var node=CreateNode(item.PartName,$"Qty {item.Quantity:g}",part?.ImagePath,item,false);
            Canvas.SetLeft(node,item.X);Canvas.SetTop(node,item.Y);Panel.SetZIndex(node,2);DesignerCanvas.Children.Add(node);
        }
    }

    private Border CreateNode(string name,string detail,string? imagePath,BomDesignerItem? item,bool root)
    {
        var panel=new StackPanel();
        panel.Children.Add(new Border { Width=54,Height=54,CornerRadius=new CornerRadius(4),Background=root?Brushes.SteelBlue:Brushes.LightSteelBlue,Child=CreateThumbnail(imagePath) });
        panel.Children.Add(new TextBlock { Text=name,FontWeight=FontWeights.Bold,FontSize=14,TextAlignment=TextAlignment.Center,Margin=new Thickness(0,5,0,0) });
        panel.Children.Add(new TextBlock { Text=detail,Foreground=Brushes.DimGray,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap });
        var border=new Border { Width=180,MinHeight=100,Padding=new Thickness(10),Background=Brushes.White,BorderBrush=root?Brushes.SteelBlue:Brushes.Gray,BorderThickness=new Thickness(root?3:1),CornerRadius=new CornerRadius(6),Child=panel,Tag=item };
        if(item!=null)
        {
            border.Cursor=Cursors.SizeAll;border.MouseLeftButtonDown+=Part_MouseLeftButtonDown;
            var menu=new ContextMenu();
            var quantity=new MenuItem { Header="Edit Quantity" };quantity.Click+=(_,_)=>EditQuantity(item);
            var remove=new MenuItem { Header="Remove From BOM" };remove.Click+=(_,_)=>Remove(item);
            var open=new MenuItem { Header="Open Part BOM" };open.Click+=(_,_)=>OpenPart(item);
            menu.Items.Add(quantity);menu.Items.Add(remove);menu.Items.Add(new Separator());menu.Items.Add(open);border.ContextMenu=menu;
        }
        return border;
    }

    private static FrameworkElement CreateThumbnail(string? path)
    {
        if(!string.IsNullOrWhiteSpace(path)) try { return new Image { Source=new BitmapImage(new Uri(path,UriKind.RelativeOrAbsolute)),Stretch=Stretch.UniformToFill }; } catch { }
        return new TextBlock { Text="Part",Foreground=Brushes.White,FontWeight=FontWeights.Bold,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center };
    }
    private void PaletteList_PreviewMouseMove(object sender,MouseEventArgs e){if(e.LeftButton==MouseButtonState.Pressed&&PaletteList.SelectedItem is BomPart part)DragDrop.DoDragDrop(PaletteList,new DataObject(DragFormat,part.PartId),DragDropEffects.Copy);}
    private void DesignerCanvas_DragOver(object sender,DragEventArgs e){e.Effects=e.Data.GetDataPresent(DragFormat)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;}
    private void DesignerCanvas_Drop(object sender,DragEventArgs e)
    {
        if(_root==null||e.Data.GetData(DragFormat)is not int partId)return;var p=e.GetPosition(DesignerCanvas);
        try{_service.AddPart(_root.PartId,partId,Math.Max(0,p.X-90),Math.Max(140,p.Y-50));Render();}catch(Exception ex){StudioMessageBox.Show(ex.Message,"Add BOM Part",MessageBoxButton.OK,MessageBoxImage.Information);}
    }
    private void Part_MouseLeftButtonDown(object sender,MouseButtonEventArgs e){_movingNode=(Border)sender;_movingItem=(BomDesignerItem)_movingNode.Tag;var p=e.GetPosition(DesignerCanvas);_moveOffset=new Point(p.X-Canvas.GetLeft(_movingNode),p.Y-Canvas.GetTop(_movingNode));_movingNode.CaptureMouse();e.Handled=true;}
    private void DesignerCanvas_MouseMove(object sender,MouseEventArgs e)
    {
        if(_movingNode==null||_movingItem==null||e.LeftButton!=MouseButtonState.Pressed)return;
        var p=e.GetPosition(DesignerCanvas);
        double x=Math.Max(0,p.X-_moveOffset.X);
        double y=Math.Max(140,p.Y-_moveOffset.Y);
        Canvas.SetLeft(_movingNode,x);Canvas.SetTop(_movingNode,y);
        var connector=DesignerCanvas.Children.OfType<Line>().FirstOrDefault(line=>ReferenceEquals(line.Tag,_movingItem));
        if(connector!=null){connector.X2=x+80;connector.Y2=y;}
    }
    private void DesignerCanvas_MouseLeftButtonUp(object sender,MouseButtonEventArgs e){if(_movingNode==null||_movingItem==null)return;_movingNode.ReleaseMouseCapture();_movingItem.X=Canvas.GetLeft(_movingNode);_movingItem.Y=Canvas.GetTop(_movingNode);_service.SavePosition(_movingItem.ParentPartId,_movingItem.ChildPartId,_movingItem.X,_movingItem.Y);_movingNode=null;_movingItem=null;Render();}
    private void EditQuantity(BomDesignerItem item){var dialog=new QuantityEditWindow(item.Quantity){Owner=Window.GetWindow(this)};if(dialog.ShowDialog()==true){_service.UpdateQuantity(item.BomId,dialog.Quantity);Render();}}
    private void Remove(BomDesignerItem item){if(StudioMessageBox.Show($"Remove {item.PartName} from this BOM?","Remove Part",MessageBoxButton.YesNo,MessageBoxImage.Warning)==MessageBoxResult.Yes){_service.RemovePart(item.BomId,item.ParentPartId,item.ChildPartId);Render();}}
    private void OpenPart(BomDesignerItem item){PartCombo.SelectedItem=_parts.FirstOrDefault(p=>p.PartId==item.ChildPartId);}
    private void Refresh_Click(object sender,RoutedEventArgs e)=>ReloadParts(_root?.PartId);
}
