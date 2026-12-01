using System.Windows;
using System.Windows.Media;
using CatoriShared.Keyframes;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class KeyframeMarkerGeometry
{
    public static bool TryGetPoint(string data, double distance, out Point point, out bool outside)
    {
        point = default; outside = false;
        if (string.IsNullOrWhiteSpace(data) || !double.IsFinite(distance) || distance < 0) return false;
        try
        {
            double length = SceneKeyframeStore.PathLength(data);
            var geometry = Geometry.Parse(data).GetFlattenedPathGeometry();
            if (length <= 0 || geometry.Figures.Count == 0) return false;
            outside = distance > length;
            geometry.GetPointAtFractionLength(Math.Clamp(distance / length, 0, 1), out point, out _);
            return true;
        }
        catch (Exception exception) when (exception is FormatException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

    public static bool TryProject(string data, Point position, out Point point, out double distance)
    {
        point = default;
        distance = 0;
        if (string.IsNullOrWhiteSpace(data) || !double.IsFinite(position.X) || !double.IsFinite(position.Y))
        {
            return false;
        }
        try
        {
            var geometry = Geometry.Parse(data).GetFlattenedPathGeometry();
            double travelled = 0;
            double best = double.PositiveInfinity;
            Point nearest = default;
            double nearestDistance = 0;
            foreach (var figure in geometry.Figures)
            {
                Point previous = figure.StartPoint;
                void Visit(Point end)
                {
                    Vector vector = end - previous;
                    double length = vector.Length;
                    if (length > 0)
                    {
                        double fraction = Math.Clamp(Vector.Multiply(position - previous, vector) / vector.LengthSquared, 0, 1);
                        Point candidate = previous + vector * fraction;
                        double separation = (candidate - position).LengthSquared;
                        if (separation < best)
                        {
                            best = separation;
                            nearest = candidate;
                            nearestDistance = travelled + length * fraction;
                        }
                        travelled += length;
                    }
                    previous = end;
                }
                foreach (var segment in figure.Segments)
                {
                    if (segment is LineSegment line)
                    {
                        Visit(line.Point);
                    }
                    else if (segment is PolyLineSegment polyline)
                    {
                        foreach (Point end in polyline.Points)
                        {
                            Visit(end);
                        }
                    }
                }
                if (figure.IsClosed)
                {
                    Visit(figure.StartPoint);
                }
            }
            point = nearest;
            distance = nearestDistance;
            return travelled > 0 && double.IsFinite(best);
        }
        catch (Exception exception) when (exception is FormatException or InvalidOperationException or ArgumentException)
        {
            return false;
        }
    }

}
