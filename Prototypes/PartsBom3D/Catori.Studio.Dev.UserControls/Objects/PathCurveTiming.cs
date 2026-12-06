using System.Windows;
using System.Windows.Media;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed record PathCurveTiming(int Index, double StartDistance, double EndDistance, double Seconds,
    Point Start, Point End, Point LabelPosition, Geometry CurveGeometry, Point Anchor)
{
    public double StartX => Start.X - 5;
    public double StartY => Start.Y - 5;
    public double EndX => End.X - 5;
    public double EndY => End.Y - 5;
    public double AnchorX => Anchor.X;
    public double AnchorY => Anchor.Y;
    public double LabelX => LabelPosition.X;
    public double LabelY => LabelPosition.Y;
    public string Caption => $"Curve {Index} ≈ {Seconds:0.###} s";
    public string Summary => $"Curve {Index}: {StartDistance:0.#}–{EndDistance:0.#} units, approximately {Seconds:0.###} s";
}
