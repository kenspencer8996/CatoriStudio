using System.Windows;
using System.Windows.Media;

namespace Catori.Studio.Dev.UserControls.Objects;

/// <summary>Adds designer-only distance marks without changing the authored geometry.</summary>
public static class PathTickGeometry
{
    public static Geometry Create(Geometry source)
    {
        var result = new GeometryGroup();
        result.Children.Add(source);
        var ticks = new StreamGeometry();
        using (var context = ticks.Open())
        {
            double travelled = 0;
            double nextTick = 100;
            var flattened = source.GetFlattenedPathGeometry(0.01, ToleranceType.Absolute);
            foreach (var figure in flattened.Figures)
            {
                Point previous = figure.StartPoint;
                void AddSegment(Point end)
                {
                    Vector direction = end - previous;
                    double length = direction.Length;
                    if (length > 0 && double.IsFinite(length))
                    {
                        Vector normal = new(-direction.Y / length * 9, direction.X / length * 9);
                        while (nextTick <= travelled + length + 0.000001)
                        {
                            Point center = previous + direction * Math.Clamp((nextTick - travelled) / length, 0, 1);
                            context.BeginFigure(center - normal, false, false);
                            context.LineTo(center + normal, true, false);
                            nextTick += 100;
                        }
                        travelled += length;
                    }
                    previous = end;
                }
                foreach (var segment in figure.Segments)
                {
                    if (segment is LineSegment line)
                    {
                        AddSegment(line.Point);
                    }
                    else if (segment is PolyLineSegment polyline)
                    {
                        foreach (Point point in polyline.Points)
                        {
                            AddSegment(point);
                        }
                    }
                }
                if (figure.IsClosed)
                {
                    AddSegment(figure.StartPoint);
                }
            }
        }
        ticks.Freeze();
        result.Children.Add(ticks);
        return result;
    }
}
