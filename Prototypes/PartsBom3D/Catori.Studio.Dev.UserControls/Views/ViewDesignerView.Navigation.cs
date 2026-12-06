using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace ViewDesignerUserControls.Views;
public partial class ViewDesignerView
{
    private Point? canvasPanStart;
    private Point canvasPanOffsets;
    private bool canvasPanMode;
    private ModelDesignerSharpDX.Views.ModelWorldSharpDXUC? panWorld;
    private static bool IsNativeViewportInput(object? source)
    {
        var element = source as DependencyObject;
        while (element is not null)
        {
            string? name = element.GetType().FullName;
            if (name is not null && (name.StartsWith("HelixToolkit.") || name == "ModelDesignerSharpDX.Views.ModelDesignerSharpDXUC" || name == "ModelDesignerSharpDX.Views.ModelWorldSharpDXUC"))
            {
                return true;
            }
            element = (element is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(element) : null) ?? LogicalTreeHelper.GetParent(element);
        }
        return false;
    }
    private void SynchronizeDesignerPanMode()
    {
        if (!ReferenceEquals(panWorld, ActiveWorld3D))
        {
            panWorld = ActiveWorld3D;
            if (canvasPanMode)
            {
                panWorld?.SetPanMode(true);
            }
        }
    }
    private void DesignerPan_Click(object sender, RoutedEventArgs e)
    {
        canvasPanMode = !canvasPanMode;
        panWorld = ActiveWorld3D;
        panWorld?.SetPanMode(canvasPanMode);
        DesignerPanButton.ToolTip = canvasPanMode ? "Pan enabled: drag the scene. Click to return to editing." : "Pan canvas (or hold Space and drag; middle drag also pans)";
    }
    private void DesignerScene_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (IsNativeViewportInput(e.OriginalSource) || e.ChangedButton != MouseButton.Middle && !(e.ChangedButton == MouseButton.Left && (canvasPanMode || Keyboard.IsKeyDown(Key.Space))))
        {
            return;
        }
        canvasPanStart = e.GetPosition(DesignerSceneScrollViewer);
        canvasPanOffsets = new Point(DesignerSceneScrollViewer.HorizontalOffset, DesignerSceneScrollViewer.VerticalOffset);
        DesignerSceneScrollViewer.CaptureMouse();
        DesignerSceneScrollViewer.Cursor = Cursors.ScrollAll;
        e.Handled = true;
    }
    private void DesignerScene_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (canvasPanStart is not Point start)
        {
            return;
        }
        var current = e.GetPosition(DesignerSceneScrollViewer);
        DesignerSceneScrollViewer.ScrollToHorizontalOffset(canvasPanOffsets.X + start.X - current.X);
        DesignerSceneScrollViewer.ScrollToVerticalOffset(canvasPanOffsets.Y + start.Y - current.Y);
        e.Handled = true;
    }
    private void DesignerScene_PreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (canvasPanStart is null)
        {
            return;
        }
        canvasPanStart = null;
        DesignerSceneScrollViewer.ReleaseMouseCapture();
        DesignerSceneScrollViewer.Cursor = null;
        e.Handled = true;
    }
    private void DesignerScene_LostMouseCapture(object sender, MouseEventArgs e)
    {
        canvasPanStart = null;
        DesignerSceneScrollViewer.Cursor = null;
    }
    private void LayoutLayer_Click(object sender, RoutedEventArgs e)
    {
        _controller.ChangeSelectedLayer((sender as FrameworkElement)?.Tag as string == "Front");
    }
}
