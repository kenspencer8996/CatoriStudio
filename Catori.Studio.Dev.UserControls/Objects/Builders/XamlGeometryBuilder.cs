
using System.Globalization;
using System.IO;
using System.Security;
using System.Text;
using System.Windows;

namespace ViewDesignerUserControls.Objects.Builders
{
    public static class XamlGeometryBuilder
    {
        public static string CreateRectangle(
            double x,
            double y,
            double width,
            double height,
            string stroke = "Black",
            string fill = "Transparent",
            double strokeThickness = 1,
            string? name = null)
        {
            var builder = new StringBuilder();

            builder.AppendLine("<Rectangle");

            AppendOptionalName(builder, name);
            builder.AppendLine($"    Canvas.Left=\"{Number(x)}\"");
            builder.AppendLine($"    Canvas.Top=\"{Number(y)}\"");
            builder.AppendLine($"    Width=\"{Number(width)}\"");
            builder.AppendLine($"    Height=\"{Number(height)}\"");
            builder.AppendLine($"    Stroke=\"{Xml(stroke)}\"");
            builder.AppendLine($"    StrokeThickness=\"{Number(strokeThickness)}\"");
            builder.AppendLine($"    Fill=\"{Xml(fill)}\" />");

            return builder.ToString();
        }

        public static string CreateEllipse(
            double x,
            double y,
            double width,
            double height,
            string stroke = "Black",
            string fill = "Transparent",
            double strokeThickness = 1,
            string? name = null)
        {
            var builder = new StringBuilder();

            builder.AppendLine("<Ellipse");

            AppendOptionalName(builder, name);
            builder.AppendLine($"    Canvas.Left=\"{Number(x)}\"");
            builder.AppendLine($"    Canvas.Top=\"{Number(y)}\"");
            builder.AppendLine($"    Width=\"{Number(width)}\"");
            builder.AppendLine($"    Height=\"{Number(height)}\"");
            builder.AppendLine($"    Stroke=\"{Xml(stroke)}\"");
            builder.AppendLine($"    StrokeThickness=\"{Number(strokeThickness)}\"");
            builder.AppendLine($"    Fill=\"{Xml(fill)}\" />");

            return builder.ToString();
        }

        public static string CreatePolygon(
            IEnumerable<Point> points,
            string stroke = "Black",
            string fill = "Transparent",
            double strokeThickness = 1,
            string? name = null)
        {
            ArgumentNullException.ThrowIfNull(points);

            List<Point> pointList = points.ToList();

            if (pointList.Count < 3)
                throw new ArgumentException(
                    "A polygon requires at least three points.",
                    nameof(points));

            return CreatePointShape(
                "Polygon",
                pointList,
                stroke,
                fill,
                strokeThickness,
                name);
        }

        public static string CreatePolyline(
            IEnumerable<Point> points,
            string stroke = "Black",
            double strokeThickness = 1,
            string? name = null)
        {
            ArgumentNullException.ThrowIfNull(points);

            List<Point> pointList = points.ToList();

            if (pointList.Count < 2)
                throw new ArgumentException(
                    "A polyline requires at least two points.",
                    nameof(points));

            return CreatePointShape(
                "Polyline",
                pointList,
                stroke,
                null,
                strokeThickness,
                name);
        }

        public static string CreatePath(
            IEnumerable<Point> points,
            bool closePath,
            string stroke = "Black",
            string fill = "Transparent",
            double strokeThickness = 1,
            string? name = null)
        {
            ArgumentNullException.ThrowIfNull(points);

            List<Point> pointList = points.ToList();

            if (pointList.Count < 2)
                throw new ArgumentException(
                    "A path requires at least two points.",
                    nameof(points));

            string pathData = CreatePathData(pointList, closePath);

            var builder = new StringBuilder();

            builder.AppendLine("<Path");

            AppendOptionalName(builder, name);
            builder.AppendLine($"    Data=\"{Xml(pathData)}\"");
            builder.AppendLine($"    Stroke=\"{Xml(stroke)}\"");
            builder.AppendLine($"    StrokeThickness=\"{Number(strokeThickness)}\"");
            builder.AppendLine($"    Fill=\"{Xml(fill)}\" />");

            return builder.ToString();
        }

        public static string CreatePathData(
            IEnumerable<Point> points,
            bool closePath)
        {
            ArgumentNullException.ThrowIfNull(points);

            List<Point> pointList = points.ToList();

            if (pointList.Count < 2)
                throw new ArgumentException(
                    "Path data requires at least two points.",
                    nameof(points));

            var builder = new StringBuilder();

            Point first = pointList[0];

            builder.Append($"M {Number(first.X)},{Number(first.Y)}");

            for (int i = 1; i < pointList.Count; i++)
            {
                Point point = pointList[i];

                builder.Append(
                    $" L {Number(point.X)},{Number(point.Y)}");
            }

            if (closePath)
                builder.Append(" Z");

            return builder.ToString();
        }

        public static string CreateCanvas(string canvasName,
            IEnumerable<string> elements,
            double? width = null,
            double? height = null)
        {
            ArgumentNullException.ThrowIfNull(elements);

            var builder = new StringBuilder();

            builder.Append(
                $"<Canvas x:Name=\"{Xml(canvasName)}\"");

            if (width.HasValue)
                builder.Append($" Width=\"{Number(width.Value)}\"");

            if (height.HasValue)
                builder.Append($" Height=\"{Number(height.Value)}\"");

            builder.AppendLine(">");

            foreach (string element in elements)
            {
                AppendIndented(builder, element, 2);
            }

            builder.AppendLine("</Canvas>");

            return builder.ToString();
        }

        private static string CreatePointShape(
            string elementName,
            IReadOnlyCollection<Point> points,
            string stroke,
            string? fill,
            double strokeThickness,
            string? name)
        {
            string pointText = string.Join(
                " ",
                points.Select(point =>
                    $"{Number(point.X)},{Number(point.Y)}"));

            var builder = new StringBuilder();

            builder.AppendLine($"<{elementName}");

            AppendOptionalName(builder, name);
            builder.AppendLine($"    Points=\"{pointText}\"");
            builder.AppendLine($"    Stroke=\"{Xml(stroke)}\"");
            builder.AppendLine($"    StrokeThickness=\"{Number(strokeThickness)}\"");

            if (fill != null)
                builder.AppendLine($"    Fill=\"{Xml(fill)}\"");

            builder.AppendLine("    />");

            return builder.ToString();
        }

        private static void AppendOptionalName(
            StringBuilder builder,
            string? name)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                builder.AppendLine(
                    $"    x:Name=\"{Xml(name)}\"");
            }
        }

        private static void AppendIndented(
            StringBuilder builder,
            string text,
            int spaces)
        {
            string indent = new(' ', spaces);

            using var reader = new StringReader(text);

            string? line;

            while ((line = reader.ReadLine()) != null)
            {
                builder.Append(indent);
                builder.AppendLine(line);
            }
        }

        private static string Number(double value)
        {
            return value.ToString(
                "0.################",
                CultureInfo.InvariantCulture);
        }

        private static string Xml(string value)
        {
            return SecurityElement.Escape(value) ?? string.Empty;
        }
    }
}
