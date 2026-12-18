using System.Windows;

namespace ModelDesignerSharpDX.Services;

public sealed class WorldScaleDrag
{
    private Point start;
    private Vector direction;
    private double sensitivity;
    private bool active;

    public void Begin(Point pointer, Point center, Point handle)
    {
        start = pointer;
        direction = handle - center;
        double span = direction.Length;
        active = double.IsFinite(span) && span >= 4;
        if (active)
        {
            direction /= span;
            sensitivity = Math.Max(48, span);
        }
    }

    public double Factor(Point pointer)
    {
        if (!active)
        {
            return 1;
        }
        double displacement = Vector.Multiply(pointer - start, direction);
        return Math.Exp(Math.Clamp(displacement / sensitivity, -25, 25));
    }
}
