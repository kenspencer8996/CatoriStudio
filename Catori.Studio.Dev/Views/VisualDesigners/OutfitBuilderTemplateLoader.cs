using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Catori.Studio.Dev.Views.VisualDesigners;
public sealed class OutfitBuilderTemplateLoader
{
    public OutfitBuilderTemplate Load(string path)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        string folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        AvatarProject project;
        if (document.RootElement.TryGetProperty("Parts", out JsonElement parts) && parts.ValueKind == JsonValueKind.Array)
        {
            AvatarExportMetadata metadata = JsonSerializer.Deserialize<AvatarExportMetadata>(document.RootElement, AvatarProject.JsonOptions)
                ?? throw new InvalidDataException("The avatar definition is empty.");
            project = FromExport(metadata, folder);
        }
        else
        {
            project = AvatarProject.Load(path);
            project.SourceImagePath = Resolve(project.SourceImagePath, folder);
            foreach (AvatarPartDefinition part in project.Parts.Values)
            {
                part.SourceImagePath = Resolve(part.SourceImagePath, folder);
                part.CleanedImagePath = Resolve(part.CleanedImagePath, folder);
                if (!part.HasSelection && part.Width > 0 && part.Height > 0)
                {
                    SetRectangle(part);
                }
            }
        }
        AvatarPartDefinition[] definitions = project.Parts.Values.Where(p => p.HasSelection).OrderBy(p => p.ZOrder).ToArray();
        if (definitions.Length == 0 || !definitions.Any(p => p.Name == "Body"))
        {
            throw new InvalidDataException("Choose an avatar definition with a Body and defined part regions.");
        }
        string[] sources = definitions.Select(p => p.SourceImagePath).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (sources.Length > 1)
        {
            throw new InvalidDataException("These selections use multiple source coordinate systems. Export the avatar and open its avatar.json to use a single assembled template.");
        }
        BitmapSource? original = File.Exists(project.SourceImagePath) ? LoadBitmap(project.SourceImagePath) : null;
        int width = Math.Max(original?.PixelWidth ?? 0, (int)Math.Ceiling(definitions.Max(p => Math.Max(p.OriginalX + p.Width, p.Polygon.Max(v => v.X)))));
        int height = Math.Max(original?.PixelHeight ?? 0, (int)Math.Ceiling(definitions.Max(p => Math.Max(p.OriginalY + p.Height, p.Polygon.Max(v => v.Y)))));
        if (width < 1 || height < 1 || width > 8192 || height > 8192)
        {
            throw new InvalidDataException("The template dimensions must be between 1 and 8192 pixels.");
        }
        BitmapSource preview = original ?? Assemble(definitions, width, height);
        if (original != null)
        {
            var extractor = new AvatarPartExtractionService();
            foreach (AvatarPartDefinition part in definitions)
            {
                extractor.Extract(preview, part);
            }
        }
        if (original != null)
        {
            var extractor = new AvatarPartExtractionService();
            foreach (AvatarPartDefinition part in definitions)
            {
                extractor.Extract(preview, part);
            }
        }
        if (original != null)
        {
            var extractor = new AvatarPartExtractionService();
            foreach (AvatarPartDefinition part in definitions)
            {
                extractor.Extract(preview, part);
            }
        }
        if (original != null)
        {
            var extractor = new AvatarPartExtractionService();
            foreach (AvatarPartDefinition part in definitions)
            {
                extractor.Extract(preview, part);
            }
        }
        if (original != null)
        {
            var extractor = new AvatarPartExtractionService();
            foreach (AvatarPartDefinition part in definitions)
            {
                extractor.Extract(preview, part);
            }
        }
        var rows = definitions.Select(p => new OutfitBuilderPart
        {
            Definition = OutfitBuilderPart.CopyDefinition(p),
            OriginalDefinition = OutfitBuilderPart.CopyDefinition(p),
            Boundary = CreateBoundary(p),
            Included = p.Name != "Head" && OutfitBuilderExportService.RuntimePartName(p.Name) != null,
        }).ToArray();
        return new OutfitBuilderTemplate { DefinitionPath = Path.GetFullPath(path), Project = project, Preview = preview, Parts = rows };
    }
    private static AvatarProject FromExport(AvatarExportMetadata metadata, string folder)
    {
        var project = new AvatarProject { Name = metadata.Name, VisualObjectType = "Avatar", SourceImagePath = Resolve(metadata.SourceImage, folder) };
        foreach (AvatarExportPart part in metadata.Parts)
        {
            var definition = new AvatarPartDefinition
            {
                Name = part.PartType.ToString(),
                SourceImagePath = project.SourceImagePath,
                OriginalX = part.OriginalX,
                OriginalY = part.OriginalY,
                Width = part.Width,
                Height = part.Height,
                PivotSourceX = part.OriginalX + part.PivotX,
                PivotSourceY = part.OriginalY + part.PivotY,
                EndJointSourceX = part.OriginalX + part.EndJointX,
                EndJointSourceY = part.OriginalY + part.EndJointY,
                HasPivot = true,
                HasEndJoint = part.HasEndJoint,
                InitialAngle = part.InitialAngle ?? 0,
                ZOrder = part.ZOrder,
                IsComplete = true,
                CleanedImagePath = Resolve(part.PngFilename, folder),
            };
            SetRectangle(definition);
            project.Parts[definition.Name] = definition;
        }
        project.EnsureParts([]);
        return project;
    }
    private static void SetRectangle(AvatarPartDefinition part)
    {
        part.SelectionShape = AvatarSelectionShape.Rectangle;
        part.Polygon = [new(part.OriginalX, part.OriginalY), new(part.OriginalX + part.Width, part.OriginalY + part.Height)];
    }
    private static string Resolve(string path, string folder)
    {
        return string.IsNullOrWhiteSpace(path) ? string.Empty : Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(folder, path));
    }
    public static BitmapSource LoadBitmap(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        bitmap.UriSource = new Uri(Path.GetFullPath(path));
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }
    private static BitmapSource Assemble(IEnumerable<AvatarPartDefinition> parts, int width, int height)
    {
        var drawing = new DrawingVisual();
        using (DrawingContext context = drawing.RenderOpen())
        {
            foreach (AvatarPartDefinition part in parts)
            {
                if (!File.Exists(part.CleanedImagePath))
                {
                    throw new FileNotFoundException($"Template image for {part.Name} was not found.", part.CleanedImagePath);
                }
                context.DrawImage(LoadBitmap(part.CleanedImagePath), new Rect(part.OriginalX, part.OriginalY, part.Width, part.Height));
            }
        }
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        bitmap.Freeze();
        return bitmap;
    }
    public static Geometry CreateBoundary(AvatarPartDefinition part)
    {
        double left = part.Polygon.Min(p => p.X);
        double top = part.Polygon.Min(p => p.Y);
        double width = part.Polygon.Max(p => p.X) - left;
        double height = part.Polygon.Max(p => p.Y) - top;
        Geometry geometry;
        if (part.SelectionShape == AvatarSelectionShape.Ellipse)
        {
            geometry = new EllipseGeometry(new Rect(left, top, width, height));
        }
        else if (part.SelectionShape == AvatarSelectionShape.Rectangle)
        {
            geometry = new RectangleGeometry(new Rect(left, top, width, height));
        }
        else
        {
            var polygon = new StreamGeometry();
            using (StreamGeometryContext context = polygon.Open())
            {
                context.BeginFigure(new Point(part.Polygon[0].X, part.Polygon[0].Y), true, true);
                context.PolyLineTo(part.Polygon.Skip(1).Select(p => new Point(p.X, p.Y)).ToArray(), true, false);
            }
            geometry = polygon;
        }
        if (part.SelectionRotationDegrees != 0)
        {
            Point center = SelectionCenter(part, left, top, width, height);
            geometry.Transform = new RotateTransform(part.SelectionRotationDegrees, center.X, center.Y);
        }
        geometry.Freeze();
        return geometry;
    }
    private static Point SelectionCenter(AvatarPartDefinition part, double left, double top, double width, double height)
    {
        if (part.SelectionShape != AvatarSelectionShape.Polygon)
        {
            return new Point(left + width / 2, top + height / 2);
        }
        double area = 0;
        double x = 0;
        double y = 0;
        for (int index = 0; index < part.Polygon.Count; index++)
        {
            AvatarPoint first = part.Polygon[index];
            AvatarPoint second = part.Polygon[(index + 1) % part.Polygon.Count];
            double cross = first.X * second.Y - second.X * first.Y;
            area += cross;
            x += (first.X + second.X) * cross;
            y += (first.Y + second.Y) * cross;
        }
        return Math.Abs(area) < .001
            ? new Point(part.Polygon.Average(p => p.X), part.Polygon.Average(p => p.Y))
            : new Point(x / (3 * area), y / (3 * area));
    }

}

