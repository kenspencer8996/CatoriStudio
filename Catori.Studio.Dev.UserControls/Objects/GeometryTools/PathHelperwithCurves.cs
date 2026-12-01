using Catori.Studio.Dev.Data.Objects;
using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Views;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Point = System.Windows.Point;
using CatoriApp.Game.Objects.AnimationOnPath;
namespace ViewDesignerUserControls.Objects.GeometryTools
{
    /// <summary>
    /// Draws a path as a sequence of points and automatically rounds meaningful bends
    /// with quadratic Bezier curves.
    /// </summary>
    public class PathHelperwithCurves
    {
        internal Func<Point, Point> ConstrainDrawingPoint { get; set; } = point => point;
        private const int PathZIndex = 2000;

        private readonly ViewDesignerView _view;
        private  SceneGeometryViewModel _layoutitem;
        private readonly List<Point> _pathPoints = new();
        private readonly List<System.Windows.Shapes.Path> _designerPaths = new();

        private Point _segmentStart;
        private Point _currentPoint;
        private bool _editMode;
        private bool _isDrawingSegment;
        private System.Windows.Shapes.Path? _previewPath;
        private System.Windows.Shapes.Path? _displayPath;
        private SceneGeometryViewModel? _activeDrawingItem;
        private SceneGeometryViewModel? _drawingLayoutItem;
        private Point? _lastPathPoint;
        public event Action<SceneGeometryViewModel>? PathChanged;

        /// <summary>
        /// Distance before and after a corner where rounding begins.
        /// Larger values produce broader curves.
        /// </summary>
        public double CornerDistance { get; set; } = 40;

        /// <summary>
        /// Minimum direction change, in degrees, required before a point is rounded.
        /// Smaller turns remain straight.
        /// </summary>
        public double MinimumTurnAngle { get; set; } = 10;

        public PathHelperwithCurves(
            ViewDesignerView view)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
        }
        public void SetLayoutItem(SceneGeometryViewModel layoutitem,string? activePathData=null)
        {
            CancelCurrentSegment();
            _layoutitem = layoutitem ?? throw new ArgumentNullException(nameof(layoutitem));
            _pathPoints.Clear();
            if(layoutitem.CurrentPoints.Count>0)
            {
                _pathPoints.AddRange(layoutitem.CurrentPoints.OrderBy(p=>p.PointIndex).Select(p=>new Point(p.X,p.Y)));
            }
            else if(!string.IsNullOrWhiteSpace(activePathData??layoutitem.ItemDataJson))
            {
                try
                {
                    _pathPoints.AddRange(PathGeometryBuilder.RecoverDesignPoints(activePathData??layoutitem.ItemDataJson!));
                    SynchronizeCurrentPoints();
                }
                catch(FormatException){ }
            }
            _lastPathPoint=_pathPoints.Count>0?_pathPoints[^1]:null;
            _drawingLayoutItem=null;
        }
        internal void HandleMouseRightButtonDown(MouseButtonEventArgs e)
        {
            CancelCurrentSegment();

            if (Mouse.Captured == _view.DesignCanvas)
            {
                _view.DesignCanvas.ReleaseMouseCapture();
            }

            // Do not set e.Handled.
            // The ContextMenu needs the right-click event.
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
        }

        internal void StartDrawing()
        {
            if (!_editMode)
                return;

            CancelCurrentSegment();

            // Continue from the end of an existing path when one is loaded.
            if (_pathPoints.Count > 0)
                _lastPathPoint = _pathPoints[^1];
        }

        internal void StopDrawing()
        {
            _editMode = false;
            CancelCurrentSegment();
            ResetDrawingSession();
        }

        internal void RemoveObjectsFromCanvas()
        {
            CancelCurrentSegment();

            foreach (var path in _designerPaths.ToList())
                _view.DesignCanvas.Children.Remove(path);

            _designerPaths.Clear();
            _displayPath = null;
            _pathPoints.Clear();

            _drawingLayoutItem = null;
            _activeDrawingItem = null;
            _lastPathPoint = null;
        }

        internal void LoadExistingPath(SceneGeometryViewModel? thisItem)
        {
            RemoveObjectsFromCanvas();

            if (string.IsNullOrWhiteSpace(thisItem?.ItemDataJson))
                return;
            _layoutitem = thisItem;
            try
            {
                Geometry geometry = Geometry.Parse(LayoutItemPathSetSerializer.GetFirstPath(thisItem.ItemDataJson));
                LoadPointsFromGeometry(geometry);

                if (_pathPoints.Count >= 2)
                {
                    // Rebuild old M/L path data using the new curve logic.
                    RebuildAndDisplayPath();
                    _lastPathPoint = _pathPoints[^1];
                }
            }
            catch (FormatException ex)
            {
                GlobalAllApps.WriteDebugInfo(
                    $"Invalid WPF path for layout item " +
                    $"{_layoutitem.SceneGeometryId}: {ex.Message}");
            }
        }

        #region Mouse Events

        internal void HandleMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            GlobalAllApps.WriteDebugInfo(
                $"Mouse left button down at {e.GetPosition(_view.DesignCanvas)}. " +
                $"EditMode: {_editMode}, IsDrawingSegment: {_isDrawingSegment}");

            if (!_editMode)
                return;

            _view.DesignCanvas.Focus();
            Point mousePoint = ConstrainDrawingPoint(e.GetPosition(_view.DesignCanvas));

            // A second click completes the rubber-band segment. Start another
            // preview immediately so a path can be drawn click-by-click.
            if (_isDrawingSegment)
            {
                if (!PointsAreEffectivelyEqual(_segmentStart, mousePoint))
                    CompleteSegment(mousePoint);
                else
                    CancelCurrentSegment();

                _segmentStart = mousePoint;
                _currentPoint = mousePoint;
                _isDrawingSegment = true;
                StartPreviewSegment(mousePoint);
                _view.DesignCanvas.CaptureMouse();
                e.Handled = true;
                return;
            }

            _drawingLayoutItem ??= _layoutitem;

            if (_drawingLayoutItem.SceneGeometryId !=
                _layoutitem.SceneGeometryId)
            {
                return;
            }

            _activeDrawingItem = _layoutitem;
            _segmentStart = _lastPathPoint ?? mousePoint;
            _currentPoint = mousePoint;
            _isDrawingSegment = true;

            StartPreviewSegment(_segmentStart);
            _view.DesignCanvas.CaptureMouse();
            e.Handled = true;
        }

        internal void HandleMouseMove(MouseEventArgs e)
        {
            if (!_isDrawingSegment || _previewPath == null)
                return;

            _currentPoint = ConstrainDrawingPoint(e.GetPosition(_view.DesignCanvas));
            _previewPath.Data = CreateSegmentGeometry(_segmentStart, _currentPoint);
        }

        internal void HandleMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            GlobalAllApps.WriteDebugInfo(
                $"Mouse left button up at {e.GetPosition(_view.DesignCanvas)}. " +
                $"EditMode: {_editMode}, IsDrawingSegment: {_isDrawingSegment}");

            if (!_isDrawingSegment)
                return;

            Point segmentEnd = ConstrainDrawingPoint(e.GetPosition(_view.DesignCanvas));

            // Drag-release completes a segment. A plain click leaves the
            // preview active for the traditional click-move-click workflow.
            if (!PointsAreEffectivelyEqual(_segmentStart, segmentEnd))
                CompleteSegment(segmentEnd);

            e.Handled = true;
        }

        #endregion

        private void CompleteSegment(Point endPoint)
        {
            if (_drawingLayoutItem == null || _previewPath == null)
            {
                CancelCurrentSegment();
                return;
            }

            if (_pathPoints.Count == 0)
                _pathPoints.Add(_segmentStart);
            else if (!PointsAreEffectivelyEqual(_pathPoints[^1], _segmentStart))
                _pathPoints.Add(_segmentStart);

            if (!PointsAreEffectivelyEqual(_pathPoints[^1], endPoint))
                _pathPoints.Add(endPoint);

            _lastPathPoint = endPoint;

            SynchronizeCurrentPoints();
            RebuildAndDisplayPath();

            GlobalAllApps.WriteDebugInfo(
                $"Curved path rebuilt. Points={_pathPoints.Count}, " +
                $"Canvas children={_view.DesignCanvas.Children.Count}, " +
                $"Start={_segmentStart}, End={endPoint}");

            ResetDrawingSegmentState(removePreview: true);
        }

        private void RebuildAndDisplayPath()
        {
            if (_pathPoints.Count < 2)
                return;

            string pathData=PathGeometryBuilder.Build(_pathPoints,CornerDistance,MinimumTurnAngle);

            _layoutitem.ItemDataJson = pathData;
            PathChanged?.Invoke(_layoutitem);
        }

        private void SynchronizeCurrentPoints()
        {
            _layoutitem.CurrentPoints=_pathPoints.Select((point,index)=>new SceneLayoutPointEntity
            {
                SceneGeometryId=_layoutitem.SceneGeometryId,
                ViewId=_layoutitem.ViewId,
                PointIndex=index,
                PointRole=index==0?"PathStart":index==_pathPoints.Count-1?"PathEnd":"PathNode",
                X=point.X,
                Y=point.Y,
                IsVisible=true
            }).ToList();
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

            Panel.SetZIndex(_previewPath, PathZIndex + 1);
            _view.DesignCanvas.Children.Add(_previewPath);
        }

        private void CancelCurrentSegment()
        {
            ResetDrawingSegmentState(removePreview: true);
        }

        private void ResetDrawingSegmentState(bool removePreview)
        {
            if (removePreview && _previewPath != null)
                _view.DesignCanvas.Children.Remove(_previewPath);

            _view.DesignCanvas.ReleaseMouseCapture();

            _previewPath = null;
            _activeDrawingItem = null;
            _isDrawingSegment = false;
        }

        private void ResetDrawingSession()
        {
            _drawingLayoutItem = null;
            _activeDrawingItem = null;
            _lastPathPoint = _pathPoints.Count > 0 ? _pathPoints[^1] : null;
        }

        private void LoadPointsFromGeometry(Geometry geometry)
        {
            _pathPoints.Clear();

            PathGeometry flattened = geometry.GetFlattenedPathGeometry();

            foreach (PathFigure figure in flattened.Figures)
            {
                AddPointIfDifferent(figure.StartPoint);

                foreach (PathSegment segment in figure.Segments)
                {
                    switch (segment)
                    {
                        case LineSegment line:
                            AddPointIfDifferent(line.Point);
                            break;

                        case PolyLineSegment polyLine:
                            foreach (Point point in polyLine.Points)
                                AddPointIfDifferent(point);
                            break;
                    }
                }
            }
        }

        private void AddPointIfDifferent(Point point)
        {
            if (_pathPoints.Count == 0 ||
                !PointsAreEffectivelyEqual(_pathPoints[^1], point))
            {
                _pathPoints.Add(point);
            }
        }

        private static string BuildRoundedPath(
            IReadOnlyList<Point> points,
            double cornerDistance,
            double minimumTurnAngle)
        {
            if (points.Count < 2)
                return string.Empty;

            if (points.Count == 2)
                return $"M {Format(points[0])} L {Format(points[1])}";

            StringBuilder path = new();
            path.Append($"M {Format(points[0])} ");

            for (int i = 1; i < points.Count - 1; i++)
            {
                Point previous = points[i - 1];
                Point corner = points[i];
                Point next = points[i + 1];

                double turnAngle = GetTurnAngle(previous, corner, next);

                if (turnAngle < minimumTurnAngle)
                {
                    path.Append($"L {Format(corner)} ");
                    continue;
                }

                double incomingDistance = Math.Min(
                    cornerDistance,
                    Distance(previous, corner) / 2.0);

                double outgoingDistance = Math.Min(
                    cornerDistance,
                    Distance(corner, next) / 2.0);

                Point curveStart = MoveToward(corner, previous, incomingDistance);
                Point curveEnd = MoveToward(corner, next, outgoingDistance);

                path.Append($"L {Format(curveStart)} ");
                path.Append($"Q {Format(corner)} {Format(curveEnd)} ");
            }

            path.Append($"L {Format(points[^1])}");
            return path.ToString();
        }

        private static double GetTurnAngle(
            Point previous,
            Point corner,
            Point next)
        {
            Vector incoming = corner - previous;
            Vector outgoing = next - corner;

            if (incoming.Length < 0.001 || outgoing.Length < 0.001)
                return 0;

            incoming.Normalize();
            outgoing.Normalize();

            double dot = Vector.Multiply(incoming, outgoing);
            dot = Math.Clamp(dot, -1.0, 1.0);

            return Math.Acos(dot) * 180.0 / Math.PI;
        }

        private static Point MoveToward(
            Point from,
            Point toward,
            double distance)
        {
            Vector direction = toward - from;

            if (direction.Length < 0.001)
                return from;

            direction.Normalize();
            return from + direction * distance;
        }

        private static double Distance(Point first, Point second)
        {
            return (second - first).Length;
        }

        private static Geometry CreateSegmentGeometry(Point startPoint, Point endPoint)
        {
            return new LineGeometry(startPoint, endPoint);
        }

        private static bool PointsAreEffectivelyEqual(Point first, Point second)
        {
            const double tolerance = 0.5;

            return Math.Abs(first.X - second.X) < tolerance &&
                   Math.Abs(first.Y - second.Y) < tolerance;
        }

        private static string Format(Point point)
        {
            return $"{point.X:0.##},{point.Y:0.##}";
        }
    }
}
