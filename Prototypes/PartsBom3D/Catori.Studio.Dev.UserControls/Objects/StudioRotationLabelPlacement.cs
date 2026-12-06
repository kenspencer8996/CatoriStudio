using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CatoriUCLibrary.Views.Airliner3D;

namespace Catori.Studio.Dev.UserControls.Objects;

internal sealed class StudioRotationLabelPlacement : IDisposable
{
    private readonly Airplane3DUC _airplane;
    private readonly FrameworkElement _viewport;
    private readonly FrameworkElement _toolbar;
    private readonly Dictionary<Border, (Point Original, Point Applied)> _positions = new();
    private bool _placing;

    public StudioRotationLabelPlacement(Airplane3DUC airplane, FrameworkElement viewport, FrameworkElement toolbar)
    {
        _airplane = airplane;
        _viewport = viewport;
        _toolbar = toolbar;
        foreach (string name in new[] { "RollAxisLabel", "PitchAxisLabel", "HeadingAxisLabel" })
        {
            if (airplane.FindName(name) is Border label)
            {
                Point position = new(Canvas.GetLeft(label), Canvas.GetTop(label));
                _positions.Add(label, (position, position));
            }
        }
        _viewport.LayoutUpdated += PlaceLabels;
    }

    private void PlaceLabels(object? sender, EventArgs e)
    {
        if (_placing || !_airplane.IsVisible || !_viewport.IsVisible || _viewport.ActualWidth < 1 || _viewport.ActualHeight < 1)
        {
            return;
        }
        _placing = true;
        try
        {
            double top = Math.Max(6, _toolbar.TranslatePoint(new Point(0, _toolbar.ActualHeight), _viewport).Y + 6);
            Rect visible = new(6, top, Math.Max(0, _viewport.ActualWidth - 12), Math.Max(0, _viewport.ActualHeight - top - 6));
            var placed = new List<Rect>();
            foreach (Border label in _positions.Keys.ToArray())
            {
                if (VisualTreeHelper.GetParent(label) is not Canvas overlay)
                {
                    continue;
                }
                Point current = new(Canvas.GetLeft(label), Canvas.GetTop(label));
                var state = _positions[label];
                Point original = current == state.Applied ? state.Original : current;
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                GeneralTransform toViewport = overlay.TransformToVisual(_viewport);
                GeneralTransform? fromViewport = toViewport.Inverse;
                if (fromViewport is null)
                {
                    continue;
                }
                Rect bounds = label.RenderTransform.TransformBounds(new Rect(label.DesiredSize));
                bounds.Offset(original.X, original.Y);
                bounds = toViewport.TransformBounds(bounds);
                double x = Math.Clamp(bounds.X, visible.Left, Math.Max(visible.Left, visible.Right - bounds.Width));
                double y = Math.Clamp(bounds.Y, visible.Top, Math.Max(visible.Top, visible.Bottom - bounds.Height));
                Rect target = new(x, y, bounds.Width, bounds.Height);
                for (int attempt = 0; attempt < 6 && placed.Any(r => r.IntersectsWith(target)); attempt++)
                {
                    double nextY = placed.Where(r => r.IntersectsWith(target)).Min(r => r.Top) - target.Height - 6;
                    target.Y = nextY >= visible.Top ? nextY
                        : Math.Min(Math.Max(visible.Top, visible.Bottom - target.Height),
                            placed.Where(r => r.IntersectsWith(target)).Max(r => r.Bottom) + 6);
                }
                Vector shift = fromViewport.Transform(target.TopLeft) - fromViewport.Transform(bounds.TopLeft);
                Point applied = original + shift;
                if ((applied - current).Length > 0.01)
                {
                    Canvas.SetLeft(label, applied.X);
                    Canvas.SetTop(label, applied.Y);
                }
                else
                {
                    applied = current;
                }
                _positions[label] = (original, applied);
                placed.Add(target);
            }
        }
        finally
        {
            _placing = false;
        }
    }

    public void Dispose()
    {
        _viewport.LayoutUpdated -= PlaceLabels;
        foreach (var entry in _positions)
        {
            Canvas.SetLeft(entry.Key, entry.Value.Original.X);
            Canvas.SetTop(entry.Key, entry.Value.Original.Y);
        }
        _positions.Clear();
    }
}
