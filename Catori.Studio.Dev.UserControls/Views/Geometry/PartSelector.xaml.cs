using Catori.Studio.Dev.Data.Data;
using ViewDesignerUserControls.ViewModels;
using ViewDesignerTool.Objects.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Catori.Studio.Dev.Data.Entities;
namespace ViewDesignerUserControls.Views;

public partial class PartSelector : UserControl
{
    public const string DragFormat="CatoriStudio.ViewPart";
    private readonly ProductBomDesignerService _parts;
    private readonly ScenePartAssignmentService _assignments;
    private SceneGeometryViewModel? _target;
    private Point _dragStart;
    private double _dragStartX;
    private double _dragStartY;
    private bool _isMoving;
    public event EventHandler? CloseRequested;
    public PartSelector()
    {
        InitializeComponent();
        _parts=new ProductBomDesignerService();
        _assignments=new ScenePartAssignmentService();
        ShowAllParts();
    }
    public void SetTarget(SceneGeometryViewModel? target)
    {
        _target=target;
        if(target==null)
        {TargetText.Text="Select a conveyor or workstation.";
            ShowAllParts();
            AssignmentText.Text="Select a target before dropping a Part.";
            return;
        }
        int capacity=_assignments.GetCapacity(target.SceneGeometryId,Math.Max(1,target.CurrentPoints.Count));
        CapacityText.Text=capacity.ToString();TargetText.Text=$"{target.ItemName} — {target.MajorItemType ?? target.ItemType}";
        PartsList.ItemsSource=_parts.GetPartsWithChildCounts().Where(p=>p.RequiredDiscreteQuantity<=capacity).ToList();
        var assigned=_assignments.GetAssignment(target.SceneGeometryId);AssignmentText.Text=assigned==null?"No Part assigned.":$"Assigned: {assigned.PartName}";
    }
    private void ShowAllParts()=>PartsList.ItemsSource=_parts.GetPartsWithChildCounts();
    public void AssignPart(int partId)
    {
        if(_target==null)throw new InvalidOperationException("Select a conveyor or workstation first.");
        _assignments.AssignPart(_target.SceneGeometryId,partId);SetTarget(_target);
    }
    public ScenePartAssignment? GetAssignment(long sceneGeometryId)
    {
        ScenePartAssignment result = _assignments.GetAssignment(sceneGeometryId);
        return result;
    }
    private void ApplyCapacity_Click(object sender,RoutedEventArgs e)
    {
        if(_target==null)return;if(!int.TryParse(CapacityText.Text,out int capacity)||capacity<0){StudioMessageBox.Show("Capacity must be zero or greater.");return;}
        _assignments.SaveCapacity(_target.SceneGeometryId,_target.MajorItemType??_target.ItemType,capacity);SetTarget(_target);
    }
    private void PartsList_PreviewMouseMove(object sender,MouseEventArgs e){if(e.LeftButton==MouseButtonState.Pressed&&PartsList.SelectedItem is BomPart part)DragDrop.DoDragDrop(PartsList,new DataObject(DragFormat,part.PartId),DragDropEffects.Link);}
    private TranslateTransform GetMoveTransform()
    {
        if(RenderTransform is not TranslateTransform transform)
        {
            transform=new TranslateTransform();
            RenderTransform=transform;
        }
        return transform;
    }
    private void DragHandle_MouseLeftButtonDown(object sender,MouseButtonEventArgs e)
    {
        if(e.OriginalSource is Button)return;
        TranslateTransform transform=GetMoveTransform();
        _dragStart=e.GetPosition(Parent as IInputElement??this);
        _dragStartX=transform.X;
        _dragStartY=transform.Y;
        _isMoving=true;
        DragHandle.CaptureMouse();
        e.Handled=true;
    }
    private void DragHandle_MouseMove(object sender,MouseEventArgs e)
    {
        if(!_isMoving||e.LeftButton!=MouseButtonState.Pressed)return;
        Point current=e.GetPosition(Parent as IInputElement??this);
        TranslateTransform transform=GetMoveTransform();
        transform.X=_dragStartX+current.X-_dragStart.X;
        transform.Y=_dragStartY+current.Y-_dragStart.Y;
        e.Handled=true;
    }
    private void DragHandle_MouseLeftButtonUp(object sender,MouseButtonEventArgs e)
    {
        if(!_isMoving)return;
        _isMoving=false;
        DragHandle.ReleaseMouseCapture();
        e.Handled=true;
    }
    private void Close_Click(object sender,RoutedEventArgs e)=>CloseRequested?.Invoke(this,EventArgs.Empty);
}
