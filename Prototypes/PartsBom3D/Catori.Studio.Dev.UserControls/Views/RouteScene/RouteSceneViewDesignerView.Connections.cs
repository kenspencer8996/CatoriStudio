using Catori.Studio.Dev.UserControls.Views.RouteScene;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Catori.Studio.Dev.UserControls.Views;

public partial class RouteSceneViewDesignerView
{
    private Thumb? _connectionThumb;
    private RouteSceneThumbnail? _connectionSource;

    private void SceneConnectionThumb_DragStarted(object sender, DragStartedEventArgs e)
    {
        if (sender is not Thumb { DataContext: RouteSceneThumbnail source } thumb || source.Scene.LayoutSceneId <= 0)
        {
            return;
        }
        _connectionThumb = thumb;
        _connectionSource = source;
        SceneThumbnailsListBox.SelectedItem = source;
        ConnectionPreviewLine.X1 = source.X + 178;
        ConnectionPreviewLine.Y1 = source.Y + 22;
        ConnectionPreviewLine.X2 = ConnectionPreviewLine.X1;
        ConnectionPreviewLine.Y2 = ConnectionPreviewLine.Y1;
        ConnectionPreviewLine.Visibility = Visibility.Visible;
        e.Handled = true;
    }

    private void SceneConnectionThumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (_connectionSource == null)
        {
            return;
        }
        Point pointer = Mouse.GetPosition(SceneCanvas);
        ConnectionPreviewLine.X2 = pointer.X;
        ConnectionPreviewLine.Y2 = pointer.Y;
        var target = FindConnectionTarget(pointer);
        ConnectionTargetBorder.Visibility = target == null ? Visibility.Collapsed : Visibility.Visible;
        if (target != null)
        {
            Canvas.SetLeft(ConnectionTargetBorder, target.X);
            Canvas.SetTop(ConnectionTargetBorder, target.Y);
        }
        e.Handled = true;
    }

    private RouteSceneThumbnail? FindConnectionTarget(Point pointer)
    {
        return Nodes.LastOrDefault(node => node != _connectionSource && node.Scene.LayoutSceneId > 0
            && new Rect(node.X, node.Y, 200, 200).Contains(pointer));
    }

    private void SceneConnectionThumb_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        var source = _connectionSource;
        var target = e.Canceled ? null : FindConnectionTarget(Mouse.GetPosition(SceneCanvas));
        _connectionSource = null;
        _connectionThumb = null;
        ConnectionPreviewLine.Visibility = Visibility.Collapsed;
        ConnectionTargetBorder.Visibility = Visibility.Collapsed;
        if (source != null && target != null)
        {
            ConnectScenes(source.Scene.LayoutSceneId, target.Scene.LayoutSceneId);
        }
        e.Handled = true;
    }

    private void ConnectionPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _connectionThumb != null)
        {
            _connectionThumb.CancelDrag();
            e.Handled = true;
        }
    }

    public void ConnectScenes(long sourceSceneId, long targetSceneId)
    {
        if (sourceSceneId == targetSceneId || sourceSceneId <= 0 || targetSceneId <= 0
            || !Nodes.Any(node => node.Scene.LayoutSceneId == sourceSceneId)
            || !Nodes.Any(node => node.Scene.LayoutSceneId == targetSceneId))
        {
            return;
        }
        int sourceIndex = _order.IndexOf(sourceSceneId);
        if (sourceIndex >= 0 && sourceIndex + 1 < _order.Count && _order[sourceIndex + 1] == targetSceneId)
        {
            return;
        }
        // RouteScene stores one ordered route: the target becomes the source's next scene.
        _order.Remove(targetSceneId);
        if (!_order.Contains(sourceSceneId))
        {
            _order.Add(sourceSceneId);
        }
        _order.Insert(_order.IndexOf(sourceSceneId) + 1, targetSceneId);
        foreach (var node in Nodes)
        {
            _positions[node.Scene.LayoutSceneId] = new Point(node.X, node.Y);
        }
        RefreshLayout(targetSceneId);
    }
}
