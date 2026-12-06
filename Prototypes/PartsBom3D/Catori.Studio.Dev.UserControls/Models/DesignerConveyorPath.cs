using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Media;
using ViewDesignerUserControls.Enums;

namespace ViewDesignerUserControls.Models;

public class DesignerConveyorPath : DesignerLayoutElement
{
    private PointCollection _renderPoints = new();

    public DesignerConveyorPath()
    {
        ElementType = LayoutElementType.Conveyor;
        Name = "Conveyor";
        Points.CollectionChanged += OnPointsChanged;
    }

    public ObservableCollection<DesignerPoint> Points { get; } = new();

    public PointCollection RenderPoints
    {
        get => _renderPoints;
        private set
        {
            _renderPoints = value;
            OnPropertyChanged(nameof(RenderPoints));
        }
    }

    public void AddPoint(double x, double y)
    {
        Points.Add(new DesignerPoint { X = x, Y = y });
        RebuildRenderPoints();
    }

    public void MoveBy(double deltaX, double deltaY)
    {
        foreach (var point in Points)
        {
            point.X += deltaX;
            point.Y += deltaY;
        }

        RebuildRenderPoints();
    }

    private void OnPointsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RebuildRenderPoints();
    }

    private void RebuildRenderPoints()
    {
        RenderPoints = new PointCollection(Points.Select(point => new Point(point.X, point.Y)));
    }
}
