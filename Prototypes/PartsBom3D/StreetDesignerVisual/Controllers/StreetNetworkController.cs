using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using StreetDesignerVisual.Models;
using StreetDesignerVisual.Services;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Controllers;
public sealed class StreetNetworkController : IDisposable
{
    private const string DragFormat = "StreetDesignerVisual.Component";
    private readonly StreetNetworkWindow view;
    private Point dragStart;
    private bool disposed;
    public StreetNetworkCameraController Camera { get; }
    public StreetComponentEditingController Editing { get; }
    public StreetNetworkConnectionController Connections { get; }
    public StreetNetworkHints Hints { get; }
    public StreetNetworkFileController Files { get; }
    public StreetNetworkInputController Input { get; }
    private readonly StreetComponentOwnership ownership;
    public StreetNetworkController(StreetNetworkWindow view)
    {
        this.view = view;
        Camera = new StreetNetworkCameraController(view);
        ownership = new StreetComponentOwnership(view.NetworkSurface);
        Editing = new StreetComponentEditingController(view);
        Connections = new StreetNetworkConnectionController(view.NetworkSurface);
        Hints = new StreetNetworkHints(view, Connections);
        Files = new StreetNetworkFileController(view, Connections);
        Input = new StreetNetworkInputController(view, this);
        view.StreetToolbox.ItemsSource = StreetToolboxCatalog.Items;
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
        if (e.LeftButton != MouseButtonState.Pressed || sender is not FrameworkElement element || element.DataContext is not StreetToolboxItem item)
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
        var viewport = view.NetworkSurface.Designer.Viewport;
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
            view.NetworkStatus.Text = $"Place {preset} at X {point.X:0.0}, Y {point.Y:0.0} ft";
            var item = StreetToolboxCatalog.Items.FirstOrDefault(item => item.Preset == preset);
            if (item is not null)
            {
                view.PlacementPreviewImage.Source = new BitmapImage(new Uri("pack://application:,,,/StreetDesignerVisual;component" + item.Icon));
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
        if (e.Data.GetData(DragFormat) is string preset && StreetToolboxCatalog.Items.Any(item => item.Preset == preset) && Placement(e) is Point3D point)
        {
            Place(preset, point);
            e.Effects = DragDropEffects.Copy;
        }
        e.Handled = true;
    }
    public WorldModelInstance Place(string preset, Point3D point)
    {
        var definition = StreetPresets.Create(preset);
        StreetToolboxPlacement.Prepare(definition, preset == "Curved street");
        var instance = view.NetworkSurface.Streets.Add(definition);
        instance.X = point.X;
        instance.Y = point.Y;
        instance.Z = point.Z;
        view.NetworkSurface.Models.Select(instance);
        Hints.Refresh();
        view.NetworkStatus.Text = $"Placed {preset}. Drag to move. Right-click to edit properties or duplicate; Widgets provides rotation and Paths provides vehicle/pedestrian route editing.";
        return instance;
    }
    public bool SnapSelected()
    {
        bool snapped = view.NetworkSurface.Models.Selected is { } selected && Connections.Snap(selected.InstanceId);
        Hints.Refresh();
        view.NetworkStatus.Text = snapped ? "Endpoints aligned and connected." : "No compatible free endpoint within 35 ft. Match road/sidewalk dimensions and elevation; snapping supports unscaled, level, two-way streets.";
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
        Hints.Dispose();
        Connections.Dispose();
        ownership.Dispose();
    }
}
