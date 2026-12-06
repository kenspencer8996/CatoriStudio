using System.Windows;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed class ContainerBoundsDrawingGesture
{
    public Point? Start { get; private set; }

    public void Begin(Point point)
    {
        Start ??= point;
    }

    public Rect? Update(Point point)
    {
        return Start is Point start ? new Rect(start, point) : null;
    }

    public Rect? Complete(Point point)
    {
        var bounds = Update(point);
        if (bounds is not { Width: >= 2, Height: >= 2 })
        {
            return null;
        }
        Reset();
        return bounds;
    }

    public void Reset()
    {
        Start = null;
    }
}
