using ViewDesignerUserControls.Models;
using ViewDesignerUserControls.Objects.Enums;
using ViewDesignerUserControls.Views;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace ViewDesignerUserControls.Controllers;

public class ViewDesignerController
{
    private WpfLayoutTypesEnum _currentLayoutType = WpfLayoutTypesEnum.Polygon;
    private UIZoneTypes _currentZoneType = UIZoneTypes.None;

    private ViewDesignerView _view;
    private RectangleHelper _rectangleHelper;
    private PolygonHelper _polygonHelper;

    public ViewDesignerController(ViewDesignerView view)
    {
        _view = view;
        _rectangleHelper = new RectangleHelper(view);
        _polygonHelper = new PolygonHelper(view);   

    }

    public void SetZoneType(UIZoneTypes zoneType)
    {
        CancelActiveDraft();
        _currentZoneType = zoneType;

        _currentLayoutType = zoneType switch
        {
            UIZoneTypes.ConveyorZone => WpfLayoutTypesEnum.Polygon,
            UIZoneTypes.PickupZone => WpfLayoutTypesEnum.Polygon,
            _ => WpfLayoutTypesEnum.Rectangle
        };
    }

    public void MouseDown(Point canvasPoint, int clickCount)
    {
        if (_currentZoneType == UIZoneTypes.None)
            return;

        switch (_currentLayoutType)
        {
            case WpfLayoutTypesEnum.Rectangle:
                StartRectangle(canvasPoint);
                break;

            case WpfLayoutTypesEnum.Polygon:
                if (clickCount > 1)
                {
                    _polygonHelper.FinishPolygon();
                    break;
                }

                _polygonHelper.AddPolygonPoint(canvasPoint);
                break;
        }
    }
    public void MouseUp(Point canvasPoint)
    {
        if (_currentZoneType == UIZoneTypes.None)
            return;

        if (_currentLayoutType == WpfLayoutTypesEnum.Rectangle)
        {
            _isDrawingRectangle = false;
        }
    }
    
 
    private void UpdateRectangle(Point point)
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
    public void MouseMove(Point canvasPoint)
    {
        if (_currentZoneType == UIZoneTypes.None)
            return;

        if (_currentLayoutType == WpfLayoutTypesEnum.Rectangle)
        {
            UpdateRectangle(canvasPoint);
        }
        else if (_currentLayoutType == WpfLayoutTypesEnum.Polygon)
        {
            UpdatePolygonPreview(canvasPoint);
        }
    }
    private void UpdatePolygonPreview(Point point)
    {
        if (!_isDrawingPolygon || _currentPolyline == null)
            return;

        if (_currentPolyline.Points.Count == 0)
            return;

        _currentPolyline.Points[^1] = point;
    }

    internal void RemoveObjectsFromCanvas()
    {
        if (_currentRectangle != null)
            _view.DesignCanvas.Children.Remove(_currentRectangle);
        if (_currentPolygon != null)
            _view.DesignCanvas.Children.Remove(_currentPolygon);
        if (_currentPolyline != null)
            _view.DesignCanvas.Children.Remove(_currentPolyline);
        foreach (var marker in _markers)
        {
            _view.DesignCanvas.Children.Remove(marker);
        }
        _markers.Clear();   
        _currentRectangle = null;
        _currentPolygon = null;
        _currentPolyline = null;
        _isDrawingRectangle = false;
        _isDrawingPolygon = false;
    }

    private void CancelActiveDraft()
    {
        if (_currentRectangle != null && _isDrawingRectangle)
        {
            _view.DesignCanvas.Children.Remove(_currentRectangle);
            _currentRectangle = null;
        }

        if (_currentPolyline != null)
        {
            _view.DesignCanvas.Children.Remove(_currentPolyline);
            _currentPolyline = null;
        }

        foreach (var marker in _markers)
        {
            _view.DesignCanvas.Children.Remove(marker);
        }
        _markers.Clear();

        _isDrawingRectangle = false;
        _isDrawingPolygon = false;
    }
}
