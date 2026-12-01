using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using ViewDesignerTool.Objects.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;

namespace ViewDesignerUserControls.Objects;

internal static partial class StartupViewViewButtonGenerator
{
    private const string StartImageViewName = "StartImage";
    private const string PlacementAreaItemName = "ViewButtonPlacementArea";
    private const double ButtonWidth = 100;
    private const double ButtonHeight = 30;
    private const double PlacementStep = 12;
    private const string StartupViewFolder = @"C:\Development\Gaming\Catori2026\Catori_2026_v1\CatoriApp\Views\Shared";

    internal static void UpdateForView(
        long locationId,
        string locationName,
        SceneGeometryRepository layoutRepository)
    {
        if (string.Equals(locationName, StartImageViewName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        long? startImageViewId = layoutRepository.GetViewIdByName(StartImageViewName);
        if (!startImageViewId.HasValue)
        {
            throw new InvalidOperationException("The Studio database does not contain the StartImage location.");
        }

        SceneGeometryEntity? placementArea = layoutRepository
            .GetSceneGeometrys(startImageViewId.Value)
            .FirstOrDefault(item => string.Equals(
                item.ItemName,
                PlacementAreaItemName,
                StringComparison.OrdinalIgnoreCase));
        if (placementArea == null || placementArea.CurrentPoints.Count < 3)
        {
            throw new InvalidOperationException(
                "Draw and save the View Button Placement Area on StartImage before generating a location.");
        }

        string xamlPath = Path.Combine(StartupViewFolder, "StartupView.xaml");
        string codeBehindPath = Path.Combine(StartupViewFolder, "StartupView.xaml.cs");
        long buttonNumber = ResolveButtonNumber(locationName, locationId);
        string buttonName = $"View{buttonNumber}Button";
        string handlerName = $"View{buttonNumber}Button_Click";
        ViewEntity? locationSettings = new ViewRepository().Get(locationId);
        string xaml = File.ReadAllText(xamlPath);
        string codeBehind = File.ReadAllText(codeBehindPath);

        if (!xaml.Contains($"x:Name=\"{buttonName}\"", StringComparison.Ordinal))
        {
            Point position = FindAvailablePosition(xaml, placementArea.CurrentPoints);
            string buttonXaml = BuildButtonXaml(
                buttonName,
                handlerName,
                locationName,
                position,
                locationSettings?.LaunchButtonImagePath,
                locationSettings?.LaunchButtonTransparent??true);
            const string xamlAnchor = "                <Button x:Name=\"RobotArmButton\"";
            int anchorIndex = xaml.IndexOf(xamlAnchor, StringComparison.Ordinal);
            if (anchorIndex < 0)
            {
                throw new InvalidOperationException("StartupView.xaml no longer contains the expected RobotArmButton insertion anchor.");
            }
            xaml = xaml.Insert(anchorIndex, buttonXaml);
            File.WriteAllText(xamlPath, xaml);
        }

        if (!codeBehind.Contains($"{handlerName}(", StringComparison.Ordinal))
        {
            string handler = BuildClickHandler(handlerName, locationId, locationName);
            const string codeAnchor = "        private void ShowFactoryView(int locationNumber)";
            int anchorIndex = codeBehind.IndexOf(codeAnchor, StringComparison.Ordinal);
            if (anchorIndex < 0)
            {
                throw new InvalidOperationException("StartupView.xaml.cs no longer contains the expected ShowFactoryView insertion anchor.");
            }
            codeBehind = codeBehind.Insert(anchorIndex, handler);
            File.WriteAllText(codeBehindPath, codeBehind);
        }
    }

    internal static bool ButtonExists(long locationId, string locationName)
    {
        long buttonNumber = ResolveButtonNumber(locationName, locationId);
        string xamlPath = Path.Combine(StartupViewFolder, "StartupView.xaml");
        return File.Exists(xamlPath)
            && File.ReadAllText(xamlPath).Contains(
                $"x:Name=\"View{buttonNumber}Button\"",
                StringComparison.Ordinal);
    }

    private static long ResolveButtonNumber(string locationName, long locationId)
    {
        Match match = TrailingNumberRegex().Match(locationName.Trim());
        return match.Success
            && long.TryParse(match.Groups["number"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long number)
            ? number
            : locationId;
    }

    private static Point FindAvailablePosition(
        string xaml,
        IReadOnlyCollection<SceneLayoutPointEntity> points)
    {
        double minX = points.Min(point => point.X);
        double maxX = points.Max(point => point.X);
        double minY = points.Min(point => point.Y);
        double maxY = points.Max(point => point.Y);
        List<Rect> occupied = ReadExistingButtonRectangles(xaml);

        for (double y = minY; y + ButtonHeight <= maxY; y += PlacementStep)
        {
            for (double x = minX; x + ButtonWidth <= maxX; x += PlacementStep)
            {
                Rect candidate = new(x, y, ButtonWidth, ButtonHeight);
                if (!RectangleIsInsidePolygon(candidate, points))
                {
                    continue;
                }
                Rect paddedCandidate = candidate;
                paddedCandidate.Inflate(8, 8);
                if (occupied.All(existing => !existing.IntersectsWith(paddedCandidate)))
                {
                    return new Point(x, y);
                }
            }
        }

        throw new InvalidOperationException(
            "No open 100 x 30 button position was found inside the StartImage placement area.");
    }

    private static List<Rect> ReadExistingButtonRectangles(string xaml)
    {
        var rectangles = new List<Rect>();
        foreach (Match match in ButtonTagRegex().Matches(xaml))
        {
            string tag = match.Value;
            if (!TryReadDouble(tag, "Canvas.Left", out double left)
                || !TryReadDouble(tag, "Canvas.Top", out double top)
                || !TryReadDouble(tag, "Width", out double width)
                || !TryReadDouble(tag, "Height", out double height))
            {
                continue;
            }
            rectangles.Add(new Rect(left, top, width, height));
        }
        return rectangles;
    }

    private static bool TryReadDouble(string tag, string attributeName, out double value)
    {
        Match match = Regex.Match(
            tag,
            $"{Regex.Escape(attributeName)}=\\\"(?<value>-?[0-9]+(?:\\.[0-9]+)?)\\\"",
            RegexOptions.CultureInvariant);
        return double.TryParse(
            match.Groups["value"].Value,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value);
    }

    private static bool RectangleIsInsidePolygon(
        Rect rectangle,
        IReadOnlyCollection<SceneLayoutPointEntity> points)
    {
        return PointIsInsidePolygon(rectangle.TopLeft, points)
            && PointIsInsidePolygon(rectangle.TopRight, points)
            && PointIsInsidePolygon(rectangle.BottomLeft, points)
            && PointIsInsidePolygon(rectangle.BottomRight, points);
    }

    private static bool PointIsInsidePolygon(
        Point point,
        IReadOnlyCollection<SceneLayoutPointEntity> sourcePoints)
    {
        SceneLayoutPointEntity[] points = sourcePoints.OrderBy(value => value.PointIndex).ToArray();
        bool inside = false;
        for (int current = 0, previous = points.Length - 1; current < points.Length; previous = current++)
        {
            SceneLayoutPointEntity a = points[current];
            SceneLayoutPointEntity b = points[previous];
            bool crosses = (a.Y > point.Y) != (b.Y > point.Y)
                && point.X < ((b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y)) + a.X;
            if (crosses)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private static string BuildButtonXaml(
        string buttonName,
        string handlerName,
        string locationName,
        Point position,
        string? imagePath,
        bool transparent)
    {
        string left = position.X.ToString("0.###", CultureInfo.InvariantCulture);
        string top = position.Y.ToString("0.###", CultureInfo.InvariantCulture);
        string safeToolTip = System.Security.SecurityElement.Escape(locationName) ?? locationName;
        var builder = new StringBuilder();
        builder.AppendLine($"                <Button x:Name=\"{buttonName}\" Style=\"{{StaticResource MapHotspotButton}}\"");
        builder.AppendLine($"                        Width=\"{ButtonWidth:0}\" Height=\"{ButtonHeight:0}\" Canvas.Left=\"{left}\" Canvas.Top=\"{top}\"");
        if(transparent||string.IsNullOrWhiteSpace(imagePath))
            builder.AppendLine($"                        Click=\"{handlerName}\" ToolTip=\"Click to open {safeToolTip}\" Background=\"{{x:Null}}\" BorderBrush=\"{{x:Null}}\" />");
        else
        {
            string safeImage=System.Security.SecurityElement.Escape(imagePath)??imagePath;
            builder.AppendLine($"                        Click=\"{handlerName}\" ToolTip=\"Click to open {safeToolTip}\">");
            builder.AppendLine($"                    <Image Source=\"{safeImage}\" Stretch=\"Uniform\" />");
            builder.AppendLine("                </Button>");
        }
        builder.AppendLine();
        return builder.ToString();
    }

    private static string BuildClickHandler(string handlerName, long locationId,string locationName)
    {
        string typeName= GlobalUsercontrolItems.ToIdentifier(locationName);
        if(char.IsDigit(typeName[0]))typeName="View"+typeName;
        var builder = new StringBuilder();
        builder.AppendLine($"        private void {handlerName}(object sender, RoutedEventArgs e)");
        builder.AppendLine("        {");
        builder.AppendLine($"            var view = new CatoriApp.Game.Views.Views.{typeName}.{typeName}View {{ Owner = this }};");
        builder.AppendLine("            view.Show();");
        builder.AppendLine("        }");
        builder.AppendLine();
        return builder.ToString();
    }

    [GeneratedRegex("<Button\\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex ButtonTagRegex();

    [GeneratedRegex("(?<number>[0-9]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex TrailingNumberRegex();
}
