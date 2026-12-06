using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CatoriShared.Keyframes;
using Catori.Studio.Dev.UserControls.Objects;
using Catori.Studio.Dev.UserControls.Views;
using ViewDesignerUserControls.Objects;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private readonly List<FrameworkElement> _keyframeMarkers = new();
    private SceneKeyframeWatcher? _markerWatcher;
    private string? _markerDefinitionFile;
    private int _keyframeReloadCount;
    private bool _markerLifecycleAttached;
    private static readonly Brush[] MarkerColors = [Brushes.DeepPink, Brushes.Cyan, Brushes.Gold, Brushes.LimeGreen, Brushes.Orange, Brushes.MediumPurple];

    internal void RefreshKeyframeMarkers()
    {
        if (!_markerLifecycleAttached)
        {
            _markerLifecycleAttached = true;
            _view.Unloaded += (_, _) =>
            {
                _markerWatcher?.Dispose(); _markerWatcher = null; _markerDefinitionFile = null;
                ClearKeyframeMarkers();
            };
            _view.Loaded += (_, _) => RefreshKeyframeMarkers();
        }
        try
        {
            if (KeyframeViewName is not string viewName || KeyframeSceneName is not string sceneName)
            {
                ClearKeyframeMarkers();
                return;
            }
            string file = SceneKeyframeStore.FileName(viewName, sceneName);
            if (!string.Equals(file, _markerDefinitionFile, StringComparison.OrdinalIgnoreCase))
            {
                ClearKeyframeMarkers();
                _markerWatcher?.Dispose();
                _markerWatcher = new SceneKeyframeWatcher(file, _view.Dispatcher);
                _markerDefinitionFile = file;
                _keyframeReloadCount = 0;
                _view.KeyframeReloadStatusText.Text = "Keyframes: waiting for updates";
                _view.KeyframeReloadStatusText.Foreground = Brushes.LightGray;
                _view.KeyframeReloadStatusText.ToolTip = file;
                _markerWatcher.DefinitionsChanged += definitions =>
                {
                    _keyframeReloadCount++;
                    _view.KeyframeReloadStatusText.Text = $"Keyframes reloaded {DateTime.Now:HH:mm:ss} (update {_keyframeReloadCount})";
                    _view.KeyframeReloadStatusText.Foreground = Brushes.LightGreen;
                    _view.KeyframeReloadStatusText.ToolTip = $"{file}\nLoaded {definitions.Frames.Count} keyframes.";
                    RenderKeyframeMarkers();
                };
            }
            RenderKeyframeMarkers();
        }
        catch (Exception exception) when (exception is IOException or ArgumentException or UnauthorizedAccessException)
        {
            ClearKeyframeMarkers();
            _view.ShowKeyframeMarkersCheckBox.ToolTip = "Keyframes: " + exception.Message;
        }
    }

    private void ClearKeyframeMarkers()
    {
        var captured = _draggedKeyframeMarker;
        _draggedKeyframeMarker = null;
        _keyframeDragDocument = null;
        _keyframeDragPathData = null;
        captured?.ReleaseMouseCapture();
        foreach (var marker in _keyframeMarkers) _view.DesignCanvas.Children.Remove(marker);
        _keyframeMarkers.Clear();
    }

    private void RenderKeyframeMarkers()
    {
        if (_draggedKeyframeMarker is not null)
        {
            return;
        }
        ClearKeyframeMarkers();
        if (_view.ShowKeyframeMarkersCheckBox.IsChecked != true || _markerWatcher == null) return;
        int missing = 0;
        for (int index = 0; index < _markerWatcher.Current.Frames.Count; index++)
        {
            var frame = _markerWatcher.Current.Frames[index];
            var path = sceneGeometrys.FirstOrDefault(item => item.SceneId == _activeScene?.LayoutSceneId
                && UIHelper.IsPlayablePath(item) && string.Equals(item.ItemName, frame.PathName, StringComparison.OrdinalIgnoreCase));
            if (path == null || !KeyframeMarkerGeometry.TryGetPoint(GetActivePathData(path), frame.KeyframeDistance, out Point point, out bool outside))
            {
                missing++;
                continue;
            }
            var marker = new KeyframeMarkerView
            {
                MarkerBrush = outside ? Brushes.Red : MarkerColors[index % MarkerColors.Length],
                MarkerNumber = index + 1,
                Tag = new KeyframeMarkerTag(index, frame, point),
                ToolTip = $"Keyframe {index + 1} · {frame.PathName}\nDistance: {frame.KeyframeDistance:0.###}\nControls: {string.Join(", ", frame.Actions.Select(action => action.ControlName))}\n"
                    + (outside ? "Distance exceeds the path; marker shown at endpoint.\n" : "") + "Drag along the path to move. Right-click to edit properties. Hold Alt to edit a marker overlapping an airplane."
            };
            marker.PreviewMouseLeftButtonDown += KeyframeMarker_MouseDown;
            marker.PreviewMouseMove += KeyframeMarker_MouseMove;
            marker.PreviewMouseLeftButtonUp += KeyframeMarker_MouseUp;
            marker.LostMouseCapture += (_, _) =>
            {
                if (ReferenceEquals(_draggedKeyframeMarker, marker))
                {
                    FinishKeyframeDrag(false);
                }
            };
            marker.PreviewMouseRightButtonDown += (_, e) =>
            {
                e.Handled = true;
                var tag = (KeyframeMarkerTag)marker.Tag;
                var overlapping = _keyframeMarkers.Select(item => (KeyframeMarkerTag)item.Tag)
                    .Where(other => (other.Point - tag.Point).Length < .01).ToList();
                if (overlapping.Count <= 1) OpenKeyframeProperties(tag);
                else
                {
                    var menu = new ContextMenu { PlacementTarget = marker };
                    foreach (var other in overlapping)
                    {
                        var entry = new MenuItem { Header = $"Keyframe {other.Index + 1} · {other.Frame.PathName} · {other.Frame.KeyframeDistance:0.###}" };
                        entry.Click += (_, _) => OpenKeyframeProperties(other);
                        menu.Items.Add(entry);
                    }
                    menu.IsOpen = true;
                }
            };
            Canvas.SetLeft(marker, point.X - marker.Width / 2);
            Canvas.SetTop(marker, point.Y - marker.Height / 2);
            Panel.SetZIndex(marker, int.MaxValue - 10);
            _view.DesignCanvas.Children.Add(marker);
            _keyframeMarkers.Add(marker);
        }
        _view.ShowKeyframeMarkersCheckBox.ToolTip = $"{_keyframeMarkers.Count} keyframe markers. Right-click to edit."
            + (missing > 0 ? $" {missing} keyframes have no matching scene path." : "");
    }

    private void OpenKeyframeProperties(KeyframeMarkerTag marker)
    {
        try
        {
            if (_markerDefinitionFile is null) return;
            var paths = sceneGeometrys.Where(item => item.SceneId == _activeScene?.LayoutSceneId && UIHelper.IsPlayablePath(item))
                .Select(item => item.ItemName).Distinct().OrderBy(name => name).ToList();
            var dialog = new KeyframePropertiesWindow(_markerDefinitionFile, marker.Index, marker.Frame.PathName, marker.Frame.KeyframeDistance, paths)
            { Owner = Window.GetWindow(_view) };
            dialog.ShowDialog();
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show(exception.Message, "Keyframe properties", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static bool IsKeyframeMarkerSource(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is FrameworkElement { Tag: KeyframeMarkerTag }) return true;
            source = source is Visual ? VisualTreeHelper.GetParent(source) : LogicalTreeHelper.GetParent(source);
        }
        return false;
    }
}
