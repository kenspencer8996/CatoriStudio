using System.Windows;
using System.Windows.Media;

namespace Catori.Studio.Dev.UserControls.Objects;

/// <summary>Estimates traversal times for authored curves without altering path or playback state.</summary>
public static class PathCurveTimingAnalyzer
{
    public static IReadOnlyList<PathCurveTiming> Analyze(string data, double durationSeconds,
        double accelerationRatio = 0, double decelerationRatio = 0)
    {
        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0
            || !double.IsFinite(accelerationRatio) || !double.IsFinite(decelerationRatio)
            || accelerationRatio < 0 || decelerationRatio < 0 || accelerationRatio + decelerationRatio > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "A positive path duration and valid acceleration/deceleration ratios are required.");
        }
        if (string.IsNullOrWhiteSpace(data))
        {
            return Array.Empty<PathCurveTiming>();
        }
        var source = PathGeometry.CreateFromGeometry(Geometry.Parse(data));
        var curves = new List<(double Start, double End, PathGeometry Geometry, int Direction)>();
        double distance = 0;
        foreach (var figure in source.Figures)
        {
            Point current = figure.StartPoint;
            bool adjoining = false;
            var gaps = new List<PathGeometry>();
            foreach (var segment in ExpandSegments(figure.Segments))
            {
                var geometry = new PathGeometry(new[]
                {
                    new PathFigure(current, new[] { segment.CloneCurrentValue() }, false)
                }) { Transform = source.Transform };
                var measured = Measure(geometry);
                double start = distance;
                distance += measured.Length;
                bool curved = segment is BezierSegment or QuadraticBezierSegment or ArcSegment
                    or PolyBezierSegment or PolyQuadraticBezierSegment;
                if (curved && measured.Length >= 1 && measured.Deflection >= 3)
                {
                    int direction = Math.Sign(measured.Turn);
                    if (adjoining && curves.Count > 0 && start - curves[^1].End <= 20
                        && curves[^1].Direction == direction && SmoothJoin(curves[^1].Geometry, geometry))
                    {
                        var previous = curves[^1];
                        foreach (var gap in gaps)
                        {
                            previous.Geometry.AddGeometry(gap);
                        }
                        previous.Geometry.AddGeometry(geometry);
                        curves[^1] = (previous.Start, distance, previous.Geometry, direction);
                    }
                    else
                    {
                        curves.Add((start, distance, geometry, direction));
                    }
                    adjoining = true;
                    gaps.Clear();
                }
                else
                {
                    if (adjoining && curves.Count > 0 && distance - curves[^1].End <= 20)
                    {
                        gaps.Add(geometry);
                    }
                    else
                    {
                        adjoining = false;
                        gaps.Clear();
                    }
                }
                current = EndPoint(segment, current);
            }
            if (figure.IsClosed)
            {
                distance += (source.Transform.Transform(current) - source.Transform.Transform(figure.StartPoint)).Length;
            }
        }
        if (!double.IsFinite(distance) || distance <= 0)
        {
            return Array.Empty<PathCurveTiming>();
        }
        var result = new List<PathCurveTiming>();
        foreach (var curve in curves)
        {
            double startTime = TimeFraction(curve.Start / distance, accelerationRatio, decelerationRatio);
            double endTime = TimeFraction(curve.End / distance, accelerationRatio, decelerationRatio);
            curve.Geometry.GetPointAtFractionLength(0, out Point start, out _);
            curve.Geometry.GetPointAtFractionLength(1, out Point end, out _);
            curve.Geometry.GetPointAtFractionLength(.5, out Point middle, out Point tangent);
            Vector normal = new(-tangent.Y, tangent.X);
            if (normal.LengthSquared > 0)
            {
                normal.Normalize();
            }
            curve.Geometry.Freeze();
            result.Add(new(result.Count + 1, curve.Start, curve.End, durationSeconds * (endTime - startTime),
                start, end, middle + normal * 18, curve.Geometry, middle));
        }
        return result;
    }

    private static double TimeFraction(double fraction, double acceleration, double deceleration)
    {
        fraction = Math.Clamp(fraction, 0, 1);
        double rate = 1 / (1 - (acceleration + deceleration) / 2);
        if (acceleration > 0 && fraction < rate * acceleration / 2)
        {
            return Math.Sqrt(2 * acceleration * fraction / rate);
        }
        if (deceleration > 0 && fraction > 1 - rate * deceleration / 2)
        {
            return 1 - Math.Sqrt(2 * deceleration * (1 - fraction) / rate);
        }
        return fraction / rate + acceleration / 2;
    }

    private static (double Length, double Turn, double Deflection) Measure(PathGeometry geometry)
    {
        double length = 0;
        double turn = 0;
        double deflection = 0;
        foreach (var figure in geometry.GetFlattenedPathGeometry(.05, ToleranceType.Absolute).Figures)
        {
            Point previous = figure.StartPoint;
            Vector? incoming = null;
            void Visit(Point end)
            {
                Vector direction = end - previous;
                if (direction.Length > 0.000001)
                {
                    length += direction.Length;
                    if (incoming is Vector before)
                    {
                        double angle = Math.Atan2(Vector.CrossProduct(before, direction), Vector.Multiply(before, direction)) * 180 / Math.PI;
                        turn += angle;
                        deflection += Math.Abs(angle);
                    }
                    incoming = direction;
                }
                previous = end;
            }
            foreach (var segment in figure.Segments)
            {
                if (segment is PolyLineSegment polyline)
                {
                    foreach (Point point in polyline.Points)
                    {
                        Visit(point);
                    }
                }
                else if (segment is LineSegment line)
                {
                    Visit(line.Point);
                }
            }
        }
        return (length, turn, deflection);
    }

    private static bool SmoothJoin(PathGeometry before, PathGeometry after)
    {
        before.GetPointAtFractionLength(1, out Point end, out Point first);
        after.GetPointAtFractionLength(0, out Point start, out Point second);
        return (end - start).Length <= 20.01
            && Math.Abs(Math.Atan2(first.X * second.Y - first.Y * second.X,
                first.X * second.X + first.Y * second.Y) * 180 / Math.PI) < 20;
    }

    private static IEnumerable<PathSegment> ExpandSegments(PathSegmentCollection segments)
    {
        foreach (var segment in segments)
        {
            if (segment is PolyQuadraticBezierSegment quadratic)
            {
                for (int index = 0; index + 1 < quadratic.Points.Count; index += 2)
                {
                    yield return new QuadraticBezierSegment(quadratic.Points[index], quadratic.Points[index + 1], quadratic.IsStroked);
                }
            }
            else if (segment is PolyBezierSegment cubic)
            {
                for (int index = 0; index + 2 < cubic.Points.Count; index += 3)
                {
                    yield return new BezierSegment(cubic.Points[index], cubic.Points[index + 1], cubic.Points[index + 2], cubic.IsStroked);
                }
            }
            else
            {
                yield return segment;
            }
        }
    }

    private static Point EndPoint(PathSegment segment, Point fallback)
    {
        return segment switch
        {
            LineSegment line => line.Point,
            BezierSegment curve => curve.Point3,
            QuadraticBezierSegment curve => curve.Point2,
            ArcSegment arc => arc.Point,
            PolyLineSegment polyline when polyline.Points.Count > 0 => polyline.Points[^1],
            PolyBezierSegment curves when curves.Points.Count > 0 => curves.Points[^1],
            PolyQuadraticBezierSegment curves when curves.Points.Count > 0 => curves.Points[^1],
            _ => fallback
        };
    }
}
