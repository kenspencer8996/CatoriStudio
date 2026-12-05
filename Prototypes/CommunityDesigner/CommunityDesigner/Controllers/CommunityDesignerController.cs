using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Models;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class CommunityDesignerController : IDisposable
{
    private const string DragFormat = "CommunityDesigner.Component";
    private readonly CommunityDesignerWindow view;
    private Point dragStart;
    private bool disposed;
    public CommunityBuildingController Buildings { get; }
    public CommunityIntersectionController Intersections { get; }
    public CommunityRouteController Routes { get; }
    public CommunityEdgeStreetController EdgeStreets { get; }
    public CommunityPerimeterController Perimeter { get; }
    public CommunityLotEditingController LotEditing { get; }
    public CommunityCameraController Camera { get; }
    public CommunityComponentEditingController Editing { get; }
    public CommunityConnectionController Connections { get; }
    public CommunityHints Hints { get; }
    public CommunityFileController Files { get; }
    public CommunityInputController Input { get; }
    private readonly CommunityComponentOwnership ownership;
    public CommunityDesignerController(CommunityDesignerWindow view)
    {
        this.view = view;
        Camera = new CommunityCameraController(view);
        ownership = new CommunityComponentOwnership(view.CommunitySurface);
        Editing = new CommunityComponentEditingController(view);
        LotEditing = new CommunityLotEditingController(view);
        Connections = new CommunityConnectionController(view.CommunitySurface);
        Hints = new CommunityHints(view, Connections);
        Files = new CommunityFileController(view, Connections);
        Input = new CommunityInputController(view, this);
        Routes = new CommunityRouteController(view);
        Intersections = new CommunityIntersectionController(view);
        Perimeter = new CommunityPerimeterController(view);
        Buildings = new CommunityBuildingController(view);
        EdgeStreets = new CommunityEdgeStreetController(view);
        view.CommunityToolbox.ItemsSource = CommunityToolboxCatalog.Items;
        view.Loaded += (_, _) => ResetPlacementCamera();
    }
    public void ResetPlacementCamera()
    {
        Camera.Reset();
    }
    public void BeginToolboxDrag(Point pointer)
    {
        dragStart = pointer;
    }
    public void DragToolbox(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || sender is not FrameworkElement element || element.DataContext is not CommunityToolboxItem item)
        {
            return;
        }
        var delta = e.GetPosition(view) - dragStart;
        if (Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance && Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        DragDrop.DoDragDrop(element, new DataObject(DragFormat, item.Preset), DragDropEffects.Copy);
        view.PlacementPreviewImage.Visibility = Visibility.Collapsed;
        e.Handled = true;
    }
    private Point3D? Placement(DragEventArgs e)
    {
        var viewport = view.CommunitySurface.Designer.Viewport;
        var pointer = e.GetPosition(viewport);
        if (pointer.X < 0 || pointer.Y < 0 || pointer.X > viewport.ActualWidth || pointer.Y > viewport.ActualHeight)
        {
            return null;
        }
        return WorldPathDrawing.ProjectToHeight(viewport, pointer, 0);
    }
    public void DragOver(DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;
        if (e.Data.GetData(DragFormat) is string preset && Placement(e) is Point3D point)
        {
            e.Effects = DragDropEffects.Copy;
            view.CommunityStatus.Text = $"Place {preset} at X {point.X:0.0}, Y {point.Y:0.0} ft";
            var item = CommunityToolboxCatalog.Items.FirstOrDefault(item => item.Preset == preset);
            if (item is not null)
            {
                view.PlacementPreviewImage.Source = new BitmapImage(new Uri("pack://application:,,,/CommunityDesigner;component" + item.Icon));
                var pointer = e.GetPosition(view.PlacementOverlay);
                Canvas.SetLeft(view.PlacementPreviewImage, pointer.X + 12);
                Canvas.SetTop(view.PlacementPreviewImage, pointer.Y + 12);
                view.PlacementPreviewImage.Visibility = Visibility.Visible;
            }
        }
        e.Handled = true;
    }
    public void Drop(DragEventArgs e)
    {
        view.PlacementPreviewImage.Visibility = Visibility.Collapsed;
        if (e.Data.GetData(DragFormat) is string preset && CommunityToolboxCatalog.Items.Any(item => item.Preset == preset) && Placement(e) is Point3D point)
        {
            try
            {
                Place(preset, point);
                e.Effects = DragDropEffects.Copy;
            }
            catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
            {
                view.CommunityStatus.Text = error.Message;
            }
        }
        e.Handled = true;
    }
    public WorldModelInstance Place(string preset, Point3D point)
    {
        var definition = StreetPresets.Create(preset);
        if (preset is "T-intersection" or "Intersection" && Intersections.TryInsert(definition, point) is { } inserted)
        {
            return inserted;
        }
        CommunityToolboxPlacement.Prepare(definition, preset == "Curved street");
        var instance = view.CommunitySurface.Streets.Add(definition);
        instance.X = point.X;
        instance.Y = point.Y;
        instance.Z = point.Z;
        view.CommunitySurface.Models.Select(instance);
        Hints.Refresh();
        view.CommunityStatus.Text = $"Placed {preset}. Drag to move. Right-click to edit properties or duplicate; Widgets provides rotation and Paths provides vehicle/pedestrian route editing.";
        return instance;
    }
    public void EditSpacing()
    {
        Buildings.Cancel();
        EdgeStreets.Cancel();
        var dialog = new StreetSpacingDialog(view);
        dialog.ShowDialog();
    }
    public void CreateCommunity()
    {
        Buildings.Cancel();
        EdgeStreets.Cancel();
        var dialog = new CreateCommunityDialog(view);
        dialog.ShowDialog();
    }
    public bool SnapSelected()
    {
        bool snapped = view.CommunitySurface.Models.Selected is { } selected && Connections.Snap(selected.InstanceId);
        Hints.Refresh();
        view.CommunityStatus.Text = snapped ? "Endpoints aligned and connected." : "No compatible free endpoint within 35 ft. Match road/sidewalk dimensions and elevation; snapping supports unscaled, level, two-way streets.";
        return snapped;
    }
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        Input.Cancel();
        Editing.Dispose();
        LotEditing.Dispose();
        EdgeStreets.Dispose();
        Buildings.Cancel();
        Hints.Dispose();
        Connections.Dispose();
        ownership.Dispose();
    }
}
