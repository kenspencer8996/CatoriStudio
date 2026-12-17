using System.Numerics;
using System.Windows;
using System.Windows.Controls;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Views;
public partial class ModelWorldSharpDXUC
{
    private PointGeometryModel3D keyframeDots = null!;
    private WorldKeyframeMarkerEditing keyframeEditing = null!;
    private ContextMenu KeyframeMarkerMenu => (ContextMenu)FindResource("WorldKeyframeMarkerMenuResource");
    private void RefreshKeyframeMarkers()
    {
        keyframeDots.Visibility = IsEditing ? Visibility.Visible : Visibility.Collapsed;
        var positions = SelectedPath is { Points.Count: > 0 } path
            ? path.Keyframes.Select(frame => WorldPathMetrics.PositionAtPercent(path, frame.PositionPercent)).Select(point => new Vector3((float)point.X, (float)point.Y, (float)point.Z))
            : Enumerable.Empty<Vector3>();
        keyframeDots.Geometry = new PointGeometry3D { Positions = new(positions) };
    }
    private bool TryBeginKeyframeDrag(Point pointer)
    {
        if (drawingPath || SelectedPath is not { } path)
        {
            return false;
        }
        var frame = keyframeEditing.Begin(path, pointer, WorldPathKeyframesGrid.SelectedItem as WorldPathKeyframe);
        if (frame is null)
        {
            return false;
        }
        Playback.Stop();
        if (!KeyframeActions.Composer.SelectFrame(this, path, frame))
        {
            keyframeEditing.End();
            return false;
        }
        EditorViewer.CaptureMouse();
        return true;
    }
    private bool TryOpenKeyframeMenu(Point pointer)
    {
        if (SelectedPath is not { } path)
        {
            return false;
        }
        var frames = keyframeEditing.HitTest(path, pointer);
        if (frames.Count == 0)
        {
            return false;
        }
        WorldPathJointToolTip.IsOpen = false;
        KeyframeMarkerMenu.DataContext = new WorldKeyframeMarkerMenuModel(path, frames, WorldPathKeyframesGrid.SelectedItem as WorldPathKeyframe);
        KeyframeMarkerMenu.PlacementTarget = EditorViewer;
        KeyframeMarkerMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        KeyframeMarkerMenu.IsOpen = true;
        return true;
    }
    private void WorldKeyframeMarkerChoice_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (((ComboBox)sender).SelectedItem is WorldPathKeyframe frame && SelectedPath is { } path)
        {
            KeyframeActions.Composer.SelectFrame(this, path, frame);
        }
    }
    private void WorldRemoveMarkerKeyframe_Click(object sender, RoutedEventArgs e)
    {
        if (IsEditing && ((FrameworkElement)sender).DataContext is WorldKeyframeMarkerMenuModel context && Paths.Items.Contains(context.Path))
        {
            Playback.Stop();
            keyframeEditing.End();
            context.Path.Keyframes.Remove(context.SelectedFrame);
        }
        KeyframeMarkerMenu.IsOpen = false;
        e.Handled = true;
    }
}
