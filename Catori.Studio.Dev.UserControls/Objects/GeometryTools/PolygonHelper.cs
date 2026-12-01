using ViewDesignerTool.Objects.Data;
using ViewDesignerUserControls.Models;
using ViewDesignerUserControls.Views;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ViewDesignerUserControls.Objects.GeometryTools
{
    public class PolygonHelper
    {
        public Polygon? _currentPolygon;
        public bool _isDrawingPolygon;
        public Polyline? _currentPolyline;
        ViewDesignerView _view;
        private List<Ellipse> _markers = new List<Ellipse>();
        public PolygonHelper(ViewDesignerView view)
        {
            _view = view;
        }
        public void AddPolygonPoint(Point point)
        {
            if (!_isDrawingPolygon || _currentPolyline == null)
            {
                _currentPolyline = new Polyline
                {
                    Stroke = Brushes.Blue,
                    StrokeThickness = 2,
                    IsHitTestVisible = false
                };

                _view.DesignCanvas.Children.Add(_currentPolyline);
                _isDrawingPolygon = true;
            }

            // First point: add real point and temp preview point
            if (_currentPolyline.Points.Count == 0)
            {
                _currentPolyline.Points.Add(point);
                _currentPolyline.Points.Add(point);
            }
            else
            {
                // Replace temp preview point with real point
                _currentPolyline.Points[^1] = point;

                // Add new temp preview point
                _currentPolyline.Points.Add(point);
            }
            AddPointMarker(point);
        }
 
        private void AddPointMarker(Point point)
        {
            var marker = new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = Brushes.White,
                IsHitTestVisible = false
            };
            _markers.Add(marker);
            Canvas.SetLeft(marker, point.X - 3);
            Canvas.SetTop(marker, point.Y - 3);

            _view.DesignCanvas.Children.Add(marker);
        }
        public List<SceneLayoutPointEntity> FinishPolygon(long locationId, long layoutpointId)
        {
            List<SceneLayoutPointEntity> layoutpoints = new List<SceneLayoutPointEntity>();
            if (_currentPolyline == null)
                return layoutpoints;

            int realPointCount = _currentPolyline.Points.Count > 0
                ? _currentPolyline.Points.Count - 1
                : 0;

            if (realPointCount < 3)
                return layoutpoints;

            double x = Canvas.GetLeft(_currentPolyline);
            if (_currentPolyline.Points.Count > 0)
                _currentPolyline.Points.RemoveAt(_currentPolyline.Points.Count - 1);
            int index = 0;  
            foreach (var item in _currentPolyline.Points)
            {
                SceneLayoutPointEntity layoutpoint = new SceneLayoutPointEntity();
                layoutpoint.PointIndex = index;
                layoutpoint.ViewId = locationId;
                layoutpoint.SceneGeometryId = layoutpointId;
                layoutpoint.X = item.X;
                layoutpoint.Y = item.Y;
                layoutpoints.Add(layoutpoint);
                index++;
            }
            _currentPolygon = new Polygon
            {
                Stroke = Brushes.Blue,
                StrokeThickness = 2,
                Fill = new SolidColorBrush(Color.FromArgb(40, 0, 0, 255)),
                IsHitTestVisible = false,
                Points = new PointCollection(_currentPolyline.Points)
            };

            _view.DesignCanvas.Children.Remove(_currentPolyline);
            _view.DesignCanvas.Children.Add(_currentPolygon);
            _view.model.Elements.Clear();

            foreach (var marker in _currentPolygon.Points)
            {
                var dsgr = new DesignerLayoutElement { X = marker.X, Y = marker.Y };
                _view.model.Elements.Add(dsgr);
            }
            //_view.model.Elements = _currentPolygon.Points.Select(p => new DesignerLayoutElement { X = p.X, Y = p.Y }).ToList();
            _currentPolyline = null;
            _isDrawingPolygon = false;
            return layoutpoints;
        }

        public void UpdatePolygonPreview(Point point)
        {
            if (!_isDrawingPolygon || _currentPolyline == null)
                return;

            if (_currentPolyline.Points.Count == 0)
                return;

            _currentPolyline.Points[^1] = point;
        }
        internal void RemoveObjectsFromCanvas()
        {
            if (_currentPolygon != null)
                _view.DesignCanvas.Children.Remove(_currentPolygon);
            if (_currentPolyline != null)
                _view.DesignCanvas.Children.Remove(_currentPolyline);
            foreach (var marker in _markers)
            {
                _view.DesignCanvas.Children.Remove(marker);
            }
            _markers.Clear();
            _isDrawingPolygon = false;
            _currentPolygon = null;
            _currentPolyline = null;

        }
    }
}