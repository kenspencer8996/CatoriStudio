using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Objects;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Views;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Point = System.Windows.Point;

namespace ViewDesignerUserControls.Objects.GeometryTools
{
    public class PathHelper
    {
        private Point _segmentStart;
        private Point _currentPoint;
        private bool _editMode;
         private bool _isDrawingSegment;
        private System.Windows.Shapes.Path? _previewPath;
        private SceneGeometryViewModel? _activeDrawingItem;
        private SceneGeometryViewModel? _drawingLayoutItem;
        private Point? _lastPathPoint;
        private Point _lastSegmentStart;
        List<System.Windows.Shapes.Path> _designerPaths = new List<System.Windows.Shapes.Path>();
        ViewDesignerView _view;
        SceneGeometryViewModel _layoutitem;
        public PathHelper(ViewDesignerView view, SceneGeometryViewModel layoutitem)
        {
            _layoutitem = layoutitem;
            _view = view;
        }

        internal void RemoveObjectsFromCanvas()
        {
            CancelCurrentSegment();

            foreach (var path in _designerPaths.ToList())
            {
                _view.DesignCanvas.Children.Remove(path);
            }

            _designerPaths.Clear();

            _drawingLayoutItem = null;
            _activeDrawingItem = null;
            _lastPathPoint = null;
        }
        private void CompleteSegment(Point endPoint)
        {
            if (_drawingLayoutItem == null || _previewPath == null)
            {
                CancelCurrentSegment();
                return;
            }

            _drawingLayoutItem.ItemDataJson = AppendSegment(
                _drawingLayoutItem.ItemDataJson,
                _segmentStart, endPoint);

            _lastPathPoint = endPoint;

            // Create a separate permanent path.
            var completedPath = new System.Windows.Shapes.Path
            {
                Data = CreateSegmentGeometry(_segmentStart, endPoint),
                Stroke = System.Windows.Media.Brushes.LimeGreen,
                StrokeThickness = 4,
                IsHitTestVisible = false,
                Tag = _drawingLayoutItem
            };

            Panel.SetZIndex(completedPath, 2000);
            _designerPaths.Add(completedPath);
            _view.DesignCanvas.Children.Add(completedPath);

            GlobalAllApps.WriteDebugInfo(
                $"Completed path added. " +
                $"Canvas children={_view.DesignCanvas.Children.Count}, " +
                $"Start={_segmentStart}, End={endPoint}");

            // Now remove the temporary dashed path.
            ResetDrawingSegmentState(removePreview: true);
        }
        private static Geometry CreateSegmentGeometry(Point startPoint, Point endPoint)
        {
            GlobalAllApps.WriteDebugInfo($"Creating segment geometry from {startPoint} to {endPoint}");
            return new LineGeometry(startPoint, endPoint);
        }
        private void CancelCurrentSegment()
        {
            ResetDrawingSegmentState(removePreview: true);
        }
        private void ResetDrawingSegmentState(bool removePreview)
        {
            if (removePreview && _previewPath != null)
            {
                _view.DesignCanvas.Children.Remove(_previewPath);
            }

            _view.DesignCanvas.ReleaseMouseCapture();

            _previewPath = null;
            _activeDrawingItem = null;
            _isDrawingSegment = false;
        }
        private string AppendSegment(
            string? existingItemDataJson,
            Point startPoint,
            Point endPoint)
        {
            GlobalAllApps.WriteDebugInfo($"Appending segment to path. Start={startPoint}, End={endPoint}, ExistingPath='{existingItemDataJson}'");
            string newSegment =
                $"M {startPoint.X:0.##},{startPoint.Y:0.##} " +
                $"L {endPoint.X:0.##},{endPoint.Y:0.##}";

            if (string.IsNullOrWhiteSpace(existingItemDataJson))
            {
                return newSegment;
            }

            return $"{existingItemDataJson.Trim()} {newSegment}";
        }
        #region Mouse Events
        internal void HandleMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            GlobalAllApps.WriteDebugInfo($"Mouse left button down at {e.GetPosition(_view.DesignCanvas)}. EditMode: {_editMode},  IsDrawingSegment: {_isDrawingSegment}");
            if (!_editMode ||  _isDrawingSegment)
                return;


            Point mousePoint = e.GetPosition(_view.DesignCanvas);

            // Lock the whole drawing session to one layout item.
            _drawingLayoutItem ??= _layoutitem;

            if (_drawingLayoutItem.SceneGeometryId !=
                _layoutitem.SceneGeometryId)
            {
                return;
            }

            // First segment starts at the click.
            // Later segments start at the previous endpoint.

            _activeDrawingItem = _layoutitem;
            _drawingLayoutItem ??= _layoutitem;

            _segmentStart = _lastPathPoint ?? mousePoint;

            _currentPoint = mousePoint;
            _isDrawingSegment = true;

            StartPreviewSegment(_segmentStart);
            _view.DesignCanvas.CaptureMouse();
            e.Handled = true;
        }
        private void StartPreviewSegment(Point startPoint)
        {
            GlobalAllApps.WriteDebugInfo($"Starting preview segment at {startPoint}");
            _previewPath = new System.Windows.Shapes.Path
            {
                Data = CreateSegmentGeometry(startPoint, startPoint),
                Stroke = Brushes.Yellow,
                StrokeThickness = 4,
                Name = "PreviewPath",
                IsHitTestVisible = false,
                StrokeDashArray = new DoubleCollection { 4, 2 }
            };

            Panel.SetZIndex(_previewPath, 2000);
            _view.DesignCanvas.Children.Add(_previewPath);
        }
        internal void HandleMouseMove(MouseEventArgs e)
        {
            Point mousePoint = e.GetPosition(_view.DesignCanvas);

            //UpdateInteractiveZoneCursor(mousePoint);

            if (!_isDrawingSegment || _previewPath == null)
                return;

            // Do not let the preview follow the cursor after the button is released.
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                CancelCurrentSegment();
                return;
            }

            _currentPoint = mousePoint;

            _previewPath.Data =
                CreateSegmentGeometry(_segmentStart, _currentPoint);
        }

        internal void HandleMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            GlobalAllApps.WriteDebugInfo($"Mouse left button up at {e.GetPosition(_view.DesignCanvas)}. EditMode: {_editMode}, IsDrawingSegment: {_isDrawingSegment}");
            if (!_isDrawingSegment)
                return;

            Point segmentEnd = e.GetPosition(_view.DesignCanvas);

            //bool endedInSameZone =
            //    _activeDrawingZone != null &&
            //    IsPointInsidePolygon(segmentEnd, _activeDrawingZone);

            GlobalAllApps.WriteDebugInfo(
                $"MouseUp: Start={_segmentStart}, End={segmentEnd}, ");

            if (
                !PointsAreEffectivelyEqual(_segmentStart, segmentEnd))
            {
                CompleteSegment(segmentEnd);
            }
            else
            {
                CancelCurrentSegment();
            }

            e.Handled = true;
        }
        #endregion
        private static bool PointsAreEffectivelyEqual(Point first, Point second)
        {
            const double tolerance = 0.5;
            return Math.Abs(first.X - second.X) < tolerance &&
                   Math.Abs(first.Y - second.Y) < tolerance;
        }
        internal void BeginEditMode()
        {
            _editMode = true;
            StartDrawing();
        }

        internal void EndEditMode()
        {
            _editMode = false;
            StopDrawing();
            CancelCurrentSegment();
            ResetDrawingSession();
        }

        internal void StartDrawing()
        {
            if (!_editMode)
                return;

            CancelCurrentSegment();
        }

        internal void StopDrawing()
        {

            if (_isDrawingSegment)
            {
                CancelCurrentSegment();
            }
            else
            {
                _view.DesignCanvas.ReleaseMouseCapture();
            }

            ResetDrawingSession();
        }

        private void ResetDrawingSession()
        {
            _drawingLayoutItem = null;
            _activeDrawingItem = null;
            _lastPathPoint = null;
        }

        internal void LoadExistingPath()
        {
            if (string.IsNullOrWhiteSpace(_layoutitem.ItemDataJson))
                return;

            Geometry geometry;

            try
            {
                geometry = Geometry.Parse(_layoutitem.ItemDataJson);
            }
            catch (FormatException ex)
            {
                GlobalAllApps.WriteDebugInfo(
                    $"Invalid WPF path for layout item " +
                    $"{_layoutitem.SceneGeometryId}: {ex.Message}");

                return;
            }

            var path = new System.Windows.Shapes.Path
            {
                Data = geometry,
                Stroke = Brushes.LimeGreen,
                StrokeThickness = 4,
                Fill = Brushes.Transparent,
                Stretch = Stretch.None,
                IsHitTestVisible = false,
                Tag = _layoutitem
            };

            Panel.SetZIndex(path, 2000);

            _designerPaths.Add(path);
            _view.DesignCanvas.Children.Add(path);
        }
    }
}
