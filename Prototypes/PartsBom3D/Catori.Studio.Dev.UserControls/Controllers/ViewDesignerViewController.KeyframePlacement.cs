using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CatoriShared.Keyframes;
using Catori.Studio.Dev.UserControls.Objects;
using ViewDesignerUserControls.Objects;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    private FrameworkElement? _draggedKeyframeMarker;
    private KeyframePropertiesDocument? _keyframeDragDocument;
    private string? _keyframeDragPathData;
    private Point _keyframeDragStart;
    private double _keyframeDragDistance;
    private bool _keyframeDragMoved;
    private Point _keyframeContextPoint;

    private void KeyframeMarker_MouseDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (sender is not FrameworkElement { Tag: KeyframeMarkerTag tag } marker || _markerDefinitionFile is null)
        {
            return;
        }
        var path = sceneGeometrys.FirstOrDefault(item => item.SceneId == _activeScene?.LayoutSceneId
            && UIHelper.IsPlayablePath(item) && string.Equals(item.ItemName, tag.Frame.PathName, StringComparison.OrdinalIgnoreCase));
        if (path is null)
        {
            return;
        }
        try
        {
            _keyframeDragDocument = new KeyframePropertiesDocument(_markerDefinitionFile, tag.Index, tag.Frame.PathName, tag.Frame.KeyframeDistance);
            _keyframeDragPathData = GetActivePathData(path);
            _keyframeDragStart = e.GetPosition(_view.DesignCanvas);
            _keyframeDragDistance = tag.Frame.KeyframeDistance;
            _keyframeDragMoved = false;
            _draggedKeyframeMarker = marker;
            if (!marker.CaptureMouse())
            {
                FinishKeyframeDrag(false);
            }
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show(exception.Message, "Move keyframe", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void KeyframeMarker_MouseMove(object sender, MouseEventArgs e)
    {
        if (!ReferenceEquals(sender, _draggedKeyframeMarker) || _draggedKeyframeMarker is null)
        {
            return;
        }
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            FinishKeyframeDrag(false);
            return;
        }
        Point mouse = e.GetPosition(_view.DesignCanvas);
        if (!_keyframeDragMoved && Math.Abs(mouse.X - _keyframeDragStart.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(mouse.Y - _keyframeDragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }
        if (KeyframeMarkerGeometry.TryProject(_keyframeDragPathData!, mouse, out Point point, out double distance))
        {
            _keyframeDragMoved = true;
            _keyframeDragDistance = distance;
            Canvas.SetLeft(_draggedKeyframeMarker, point.X - 10);
            Canvas.SetTop(_draggedKeyframeMarker, point.Y - 10);
            _draggedKeyframeMarker.ToolTip = $"Distance: {distance:0.###} · release to save";
        }
        e.Handled = true;
    }

    private void KeyframeMarker_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (ReferenceEquals(sender, _draggedKeyframeMarker))
        {
            FinishKeyframeDrag(true);
            e.Handled = true;
        }
    }

    private void FinishKeyframeDrag(bool save)
    {
        var marker = _draggedKeyframeMarker;
        var document = _keyframeDragDocument;
        _draggedKeyframeMarker = null;
        _keyframeDragDocument = null;
        _keyframeDragPathData = null;
        marker?.ReleaseMouseCapture();
        try
        {
            if (save && _keyframeDragMoved && document is not null)
            {
                document.Frame["KeyframeDistance"] = _keyframeDragDistance;
                document.Save();
            }
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show(exception.Message, "Move keyframe", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        _markerDefinitionFile = null;
        RefreshKeyframeMarkers();
    }

    internal void AddKeyframeAtContextPoint()
    {
        try
        {
            if (_selectedGeometry is null || !UIHelper.IsPlayablePath(_selectedGeometry)
                || KeyframeViewName is not string viewName || KeyframeSceneName is not string sceneName)
            {
                return;
            }
            if (!KeyframeMarkerGeometry.TryProject(GetActivePathData(_selectedGeometry), _keyframeContextPoint, out _, out double distance))
            {
                return;
            }
            string file = SceneKeyframeStore.FileName(viewName, sceneName);
            int index = KeyframePlacementStore.Add(file, _selectedGeometry.ItemName, distance);
            _view.ShowKeyframeMarkersCheckBox.IsChecked = true;
            _markerDefinitionFile = null;
            RefreshKeyframeMarkers();
            OpenKeyframeProperties(new KeyframeMarkerTag(index,
                new SceneKeyframeEntity { PathName = _selectedGeometry.ItemName, KeyframeDistance = distance }, default));
        }
        catch (Exception exception)
        {
            StudioMessageBox.Show(exception.Message, "Add keyframe", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
