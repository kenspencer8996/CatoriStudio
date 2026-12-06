using System.Windows;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class PathCurveTimingLabelLayout
{
    public static IReadOnlyList<PathCurveTiming> Arrange(IReadOnlyList<PathCurveTiming> curves, Size workspace)
    {
        const double width = 185;
        const double height = 34;
        double maxLeft = Math.Max(0, workspace.Width - width);
        double maxTop = Math.Max(0, workspace.Height - height);
        var occupied = new List<Rect>();
        var result = new List<PathCurveTiming>();
        foreach (var curve in curves)
        {
            double left = Math.Clamp(curve.LabelX, 0, maxLeft);
            double top = Math.Clamp(curve.LabelY, 0, maxTop);
            var position = new Rect(left, top, width, height);
            for (int attempt = 0; attempt < curves.Count * 2 + 2; attempt++)
            {
                double offset = attempt % 2 == 0 ? attempt / 2 : -(attempt + 1) / 2;
                double candidateTop = top + offset * (height + 4);
                if (candidateTop < 0 || candidateTop > maxTop)
                {
                    continue;
                }
                var candidate = new Rect(left, candidateTop, width, height);
                if (!occupied.Any(rectangle => rectangle.IntersectsWith(candidate)))
                {
                    position = candidate;
                    break;
                }
            }
            occupied.Add(position);
            result.Add(curve with { LabelPosition = position.TopLeft });
        }
        return result;
    }
}
