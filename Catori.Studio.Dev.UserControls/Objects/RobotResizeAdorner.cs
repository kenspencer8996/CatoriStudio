using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace ViewDesignerUserControls.Objects;

public sealed class RobotResizeAdorner : Adorner
{
    private const double HandleSize = 14;
    private readonly double _minimumWidth;
    private readonly VisualCollection _visuals;
    private readonly FrameworkElement _robot;
    private readonly Action _resizeCompleted;
    private double _startWidth;
    private double _startHeight;
    private double _startLeft;
    private double _startTop;
    private Canvas? _designCanvas;
    private Point _startPointer;

    public RobotResizeAdorner(FrameworkElement robot, Action resizeCompleted, double minimumWidth = 100) : base(robot)
    {
        if (!double.IsFinite(minimumWidth) || minimumWidth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumWidth));
        }
        _minimumWidth = minimumWidth;
        _robot = robot;
        _resizeCompleted = resizeCompleted;
        _visuals = new VisualCollection(this);
        AddHandle(HorizontalAlignment.Left, VerticalAlignment.Top, Cursors.SizeNWSE);
        AddHandle(HorizontalAlignment.Right, VerticalAlignment.Top, Cursors.SizeNESW);
        AddHandle(HorizontalAlignment.Left, VerticalAlignment.Bottom, Cursors.SizeNESW);
        AddHandle(HorizontalAlignment.Right, VerticalAlignment.Bottom, Cursors.SizeNWSE);
    }

    protected override int VisualChildrenCount => _visuals.Count;
    protected override Visual GetVisualChild(int index) => _visuals[index];

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (Thumb thumb in _visuals)
        {
            double x = thumb.HorizontalAlignment == HorizontalAlignment.Left ? -HandleSize / 2 : finalSize.Width - HandleSize / 2;
            double y = thumb.VerticalAlignment == VerticalAlignment.Top ? -HandleSize / 2 : finalSize.Height - HandleSize / 2;
            thumb.Arrange(new Rect(x, y, HandleSize, HandleSize));
        }
        return finalSize;
    }

    private void AddHandle(HorizontalAlignment horizontal, VerticalAlignment vertical, Cursor cursor)
    {
        var thumb = new Thumb
        {
            Width = HandleSize,
            Height = HandleSize,
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
            Cursor = cursor,
            Background = Brushes.DeepSkyBlue,
            BorderBrush = Brushes.White,
            BorderThickness = new Thickness(2)
        };
        thumb.DragStarted += Handle_DragStarted;
        thumb.DragDelta += Handle_DragDelta;
        thumb.DragCompleted += Handle_DragCompleted;
        _visuals.Add(thumb);
    }

    private void Handle_DragStarted(object sender, DragStartedEventArgs e)
    {
        _startWidth = PositiveSize(_robot.ActualWidth, _robot.Width, 800);
        _startHeight = PositiveSize(_robot.ActualHeight, _robot.Height, 600);
        _startLeft = CanvasCoordinate(Canvas.GetLeft(_robot));
        _startTop = CanvasCoordinate(Canvas.GetTop(_robot));
        _designCanvas = FindAncestorCanvas(_robot);
        _startPointer = Mouse.GetPosition(_designCanvas ?? _robot);
    }

    private void Handle_DragDelta(object sender, DragDeltaEventArgs e)
    {
        if (sender is not Thumb thumb || _startWidth <= 0 || _startHeight <= 0)
            return;

        Point pointer = Mouse.GetPosition(_designCanvas ?? _robot);
        double horizontalChange = pointer.X - _startPointer.X;
        double verticalChange = pointer.Y - _startPointer.Y;
        double horizontalDirection = thumb.HorizontalAlignment == HorizontalAlignment.Left ? -1 : 1;
        double verticalDirection = thumb.VerticalAlignment == VerticalAlignment.Top ? -1 : 1;
        double horizontalScale = (_startWidth + horizontalDirection * horizontalChange) / _startWidth;
        double verticalScale = (_startHeight + verticalDirection * verticalChange) / _startHeight;
        double scale = Math.Abs(horizontalScale - 1) >= Math.Abs(verticalScale - 1)
            ? horizontalScale
            : verticalScale;
        scale = Math.Max(_minimumWidth / _startWidth, scale);

        double width = _startWidth * scale;
        double height = _startHeight * scale;
        _robot.Width = width;
        _robot.Height = height;
        if (thumb.HorizontalAlignment == HorizontalAlignment.Left)
            Canvas.SetLeft(_robot, _startLeft + _startWidth - width);
        if (thumb.VerticalAlignment == VerticalAlignment.Top)
            Canvas.SetTop(_robot, _startTop + _startHeight - height);
    }

    private void Handle_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        _resizeCompleted();
        InvalidateArrange();
    }

    private static double PositiveSize(double actual, double explicitSize, double fallback) =>
        actual > 0 ? actual : explicitSize > 0 && !double.IsNaN(explicitSize) ? explicitSize : fallback;

    private static double CanvasCoordinate(double value) => double.IsNaN(value) ? 0 : value;

    private static Canvas? FindAncestorCanvas(DependencyObject element)
    {
        DependencyObject? current = element;
        while (current != null)
        {
            if (current is Canvas canvas)
                return canvas;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}
