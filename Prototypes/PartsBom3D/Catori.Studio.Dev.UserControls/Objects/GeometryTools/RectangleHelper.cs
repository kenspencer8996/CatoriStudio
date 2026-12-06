using ViewDesignerUserControls.Views;
using System.Windows.Controls;
using ViewDesignerTool.Objects.Data;
using System.Windows.Media;
namespace ViewDesignerUserControls.Objects.GeometryTools
{
    public class RectangleHelper
    {
        public bool _isDrawingRectangle;
        public System.Windows.Shapes.Rectangle? _currentRectangle;
        ViewDesignerView _view;
        System.Windows.Point _startPoint;
        public RectangleHelper(ViewDesignerView view) 
        {
            _view = view;
        }
        public void StartRectangle(System.Windows.Point point)
        {
            RemoveObjectsFromCanvas();
            _startPoint = point;

            _currentRectangle = _view.GeometryRectangleDrawingPreview;
            _currentRectangle.Width = 1;
            _currentRectangle.Height = 1;
            _currentRectangle.Visibility = System.Windows.Visibility.Visible;
            Canvas.SetLeft(_currentRectangle, point.X);
            Canvas.SetTop(_currentRectangle, point.Y);
            _isDrawingRectangle = true;
        }
        public void UpdateRectangle(System.Windows.Point point)
        {
            if (!_isDrawingRectangle || _currentRectangle == null)
                return;

            double left = Math.Min(_startPoint.X, point.X);
            double top = Math.Min(_startPoint.Y, point.Y);

            double width = Math.Abs(point.X - _startPoint.X);
            double height = Math.Abs(point.Y - _startPoint.Y);

            Canvas.SetLeft(_currentRectangle, left);
            Canvas.SetTop(_currentRectangle, top);

            _currentRectangle.Width = width;
            _currentRectangle.Height = height;
        }

        internal List<SceneLayoutPointEntity> CompleteRectangle(long locationId, long layoutItemId)
        {
            if (_currentRectangle == null || _currentRectangle.Width <= 0 || _currentRectangle.Height <= 0)
                return [];

            double left = Canvas.GetLeft(_currentRectangle);
            double top = Canvas.GetTop(_currentRectangle);
            double right = left + _currentRectangle.Width;
            double bottom = top + _currentRectangle.Height;
            System.Windows.Point[] corners =
            [
                new(left, top), new(right, top), new(right, bottom),
                new(left, bottom), new(left, top)
            ];

            _isDrawingRectangle = false;
            return corners.Select((point, index) => new SceneLayoutPointEntity
            {
                ViewId = locationId,
                SceneGeometryId = layoutItemId,
                PointIndex = index,
                X = point.X,
                Y = point.Y,
                IsVisible = true
            }).ToList();
        }

        internal void RemoveObjectsFromCanvas()
        {
            if (_currentRectangle != null)
                _currentRectangle.Visibility = System.Windows.Visibility.Collapsed;
            _currentRectangle = null;
            _isDrawingRectangle = false;
        }
    }
}

