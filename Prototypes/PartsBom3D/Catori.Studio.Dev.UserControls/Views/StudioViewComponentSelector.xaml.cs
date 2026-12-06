using Catori.Studio.Dev.Data.Data;
using ViewDesignerTool.Objects.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ViewDesignerUserControls.Views;

public partial class StudioViewComponentSelector : UserControl
{
    public const string DragFormat="CatoriStudio.LayoutComponent";
    private readonly StudioViewComponentService _service;
    private readonly AvatarService _avatarService;
    private string? _kindFilter;
    private Point _dragStart;private double _dragStartX,_dragStartY;private bool _isMoving;
    public event EventHandler? CloseRequested;
     public StudioViewComponentSelector(){InitializeComponent();
        _service=new();
        _avatarService=new();Reload();}
    public void Reload()
    {
        _service.EnsureBuiltInComponents();
        var components=_service.GetAll().Where(value=>string.IsNullOrWhiteSpace(_kindFilter)
            ||string.Equals(value.ComponentKind,_kindFilter,StringComparison.OrdinalIgnoreCase)).Cast<object>().ToList();
        if(string.Equals(_kindFilter,"Avatar",StringComparison.OrdinalIgnoreCase))
        {
            var publishedNames=components.OfType<StudioViewComponentModel>().Select(value=>value.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            components.AddRange(_avatarService.GetAll().Where(value=>!publishedNames.Contains(value.Name)).Cast<object>());
        }
        ComponentsList.ItemsSource=components;
    }
    public void ShowKind(string? kind)
    {
        _kindFilter=kind;TitleText.Text=string.IsNullOrWhiteSpace(kind)?"Layout Components":$"{kind} Selector";Reload();
    }
    private void ComponentsList_PreviewMouseMove(object sender,MouseEventArgs e)
    {
        if(e.LeftButton!=MouseButtonState.Pressed)return;
        if(ComponentsList.SelectedItem is StudioViewComponentModel component)
            DragDrop.DoDragDrop(ComponentsList,new DataObject(DragFormat,component),DragDropEffects.Copy);
        else if(ComponentsList.SelectedItem is AvatarModel avatar)
            DragDrop.DoDragDrop(ComponentsList,new DataObject(ViewDesignerUserControls.Controllers.ViewDesignerViewController.AvatarDragFormat,avatar),DragDropEffects.Copy);
    }
    private TranslateTransform GetMoveTransform(){if(RenderTransform is TranslateTransform transform)return transform;transform=new TranslateTransform();RenderTransform=transform;return transform;}
    private void DragHandle_MouseLeftButtonDown(object sender,MouseButtonEventArgs e){if(e.OriginalSource is Button)return;var transform=GetMoveTransform();_dragStart=e.GetPosition(Parent as IInputElement??this);_dragStartX=transform.X;_dragStartY=transform.Y;_isMoving=true;DragHandle.CaptureMouse();e.Handled=true;}
    private void DragHandle_MouseMove(object sender,MouseEventArgs e){if(!_isMoving||e.LeftButton!=MouseButtonState.Pressed)return;var current=e.GetPosition(Parent as IInputElement??this);var transform=GetMoveTransform();transform.X=_dragStartX+current.X-_dragStart.X;transform.Y=_dragStartY+current.Y-_dragStart.Y;e.Handled=true;}
    private void DragHandle_MouseLeftButtonUp(object sender,MouseButtonEventArgs e){if(!_isMoving)return;_isMoving=false;DragHandle.ReleaseMouseCapture();e.Handled=true;}
    private void Refresh_Click(object sender,RoutedEventArgs e)=>Reload();
    private void Close_Click(object sender,RoutedEventArgs e)=>CloseRequested?.Invoke(this,EventArgs.Empty);
}
