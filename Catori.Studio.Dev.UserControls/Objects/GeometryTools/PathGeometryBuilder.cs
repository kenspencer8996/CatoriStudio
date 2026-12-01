using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace ViewDesignerUserControls.Objects.GeometryTools;

internal static class PathGeometryBuilder
{
    internal static string Build(IReadOnlyList<Point> points,double cornerDistance=40,double minimumTurnAngle=10)
    {
        if(points.Count<2)return string.Empty;
        if(points.Count==2)return $"M {Format(points[0])} L {Format(points[1])}";
        StringBuilder path=new();
        path.Append($"M {Format(points[0])} ");
        for(int i=1;i<points.Count-1;i++)
        {
            Point previous=points[i-1];
            Point corner=points[i];
            Point next=points[i+1];
            if(GetTurnAngle(previous,corner,next)<minimumTurnAngle)
            {
                path.Append($"L {Format(corner)} ");
                continue;
            }
            double incoming=Math.Min(cornerDistance,Distance(previous,corner)/2.0);
            double outgoing=Math.Min(cornerDistance,Distance(corner,next)/2.0);
            path.Append($"L {Format(MoveToward(corner,previous,incoming))} ");
            path.Append($"Q {Format(corner)} {Format(MoveToward(corner,next,outgoing))} ");
        }
        path.Append($"L {Format(points[^1])}");
        return path.ToString();
    }

    internal static List<Point> RecoverDesignPoints(string? pathData)
    {
        if(string.IsNullOrWhiteSpace(pathData)||pathData.Trim() is "[]" or "null")return [];
        PathGeometry geometry=PathGeometry.CreateFromGeometry(Geometry.Parse(pathData));
        List<Point> result=[];
        foreach(PathFigure figure in geometry.Figures)
        {
            AddDistinct(result,figure.StartPoint);
            for(int i=0;i<figure.Segments.Count;i++)
            {
                PathSegment segment=figure.Segments[i];
                switch(segment)
                {
                    case LineSegment line when i+1<figure.Segments.Count&&figure.Segments[i+1] is QuadraticBezierSegment:
                        // Generated curve lead-in; the following control point is the original node.
                        break;
                    case LineSegment line:
                        AddDistinct(result,line.Point);
                        break;
                    case QuadraticBezierSegment curve:
                        AddDistinct(result,curve.Point1);
                        break;
                    case PolyLineSegment polyLine:
                        foreach(Point point in polyLine.Points)AddDistinct(result,point);
                        break;
                    case BezierSegment bezier:
                        AddDistinct(result,bezier.Point3);
                        break;
                }
            }
        }
        return result;
    }

    private static void AddDistinct(List<Point> points,Point point)
    {
        if(points.Count==0||(points[^1]-point).Length>.5)points.Add(point);
    }
    private static double GetTurnAngle(Point previous,Point corner,Point next)
    {
        Vector incoming=corner-previous;
        Vector outgoing=next-corner;
        if(incoming.Length<.001||outgoing.Length<.001)return 0;
        incoming.Normalize();outgoing.Normalize();
        return Math.Acos(Math.Clamp(Vector.Multiply(incoming,outgoing),-1,1))*180/Math.PI;
    }
    private static Point MoveToward(Point from,Point toward,double distance)
    {
        Vector direction=toward-from;
        if(direction.Length<.001)return from;
        direction.Normalize();return from+direction*distance;
    }
    private static double Distance(Point first,Point second)=>(second-first).Length;
    private static string Format(Point point)=>string.Create(CultureInfo.InvariantCulture,$"{point.X:0.##},{point.Y:0.##}");
}
