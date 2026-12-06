using Catori.Studio.Dev.Data.Repositories;
using Catori.Studio.Dev.UserControls.ViewModels;
using System.Windows;
using ViewDesignerUserControls.Views;

namespace ViewDesignerUserControls.Controllers;

public partial class ViewDesignerViewController
{
    /// <summary>
    /// Performs the controller operation 'Cancel Active Draft'.
    /// </summary>
    private void CancelActiveDraft()
    {
        if (_rectangleHelper._currentRectangle != null && _rectangleHelper._isDrawingRectangle)
        {
            _view.DesignCanvas.Children.Remove(_rectangleHelper._currentRectangle);
            _rectangleHelper._currentRectangle = null;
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

        _rectangleHelper._isDrawingRectangle = false;
        _polygonHelper._isDrawingPolygon = false;
    }
}

