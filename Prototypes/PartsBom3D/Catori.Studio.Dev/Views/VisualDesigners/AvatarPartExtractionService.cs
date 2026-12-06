using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Catori.Studio.Dev.Views.VisualDesigners;

public sealed record ExtractedAvatarPart(
    BitmapSource Bitmap,
    int X,
    int Y,
    double PivotX,
    double PivotY
);

public sealed class AvatarPartExtractionService
{
    public ExtractedAvatarPart? Extract(BitmapSource source, AvatarPartDefinition definition)
    {
        if (!definition.HasSelection)
            return null;
        var boundsPoints = RotatedBoundsPoints(definition);
        int x0 = Math.Max(0, (int)Math.Floor(boundsPoints.Min(p => p.X)));
        int y0 = Math.Max(0, (int)Math.Floor(boundsPoints.Min(p => p.Y)));
        int x1 = Math.Min(source.PixelWidth, (int)Math.Ceiling(boundsPoints.Max(p => p.X)));
        int y1 = Math.Min(source.PixelHeight, (int)Math.Ceiling(boundsPoints.Max(p => p.Y)));
        if (x1 <= x0 || y1 <= y0)
            return null;
        BitmapSource converted =
            source.Format == PixelFormats.Bgra32
                ? source
                : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int sourceStride = converted.PixelWidth * 4;
        byte[] sourcePixels = new byte[sourceStride * converted.PixelHeight];
        converted.CopyPixels(sourcePixels, sourceStride, 0);
        int width = x1 - x0,
            height = y1 - y0,
            stride = width * 4;
        byte[] output = new byte[stride * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
            if (Contains(definition, x + x0 + .5, y + y0 + .5))
            {
                int si = (y + y0) * sourceStride + (x + x0) * 4,
                    di = y * stride + x * 4;
                Buffer.BlockCopy(sourcePixels, si, output, di, 4);
            }
        ClearEdgeConnectedBackground(
            output,
            width,
            height,
            stride,
            SourceBackgroundColor(sourcePixels, converted.PixelWidth, converted.PixelHeight, sourceStride)
        );
        var bitmap = BitmapSource.Create(
            width,
            height,
            source.DpiX,
            source.DpiY,
            PixelFormats.Bgra32,
            null,
            output,
            stride
        );
        bitmap.Freeze();
        definition.OriginalX = x0;
        definition.OriginalY = y0;
        definition.Width = width;
        definition.Height = height;
        return new(bitmap, x0, y0, definition.PivotSourceX - x0, definition.PivotSourceY - y0);
    }

    private static (byte B, byte G, byte R) SourceBackgroundColor(
        byte[] pixels,
        int width,
        int height,
        int stride
    )
    {
        int[] offsets =
        [
            0,
            (width - 1) * 4,
            (height - 1) * stride,
            (height - 1) * stride + (width - 1) * 4,
        ];
        return (
            (byte)offsets.Average(offset => pixels[offset]),
            (byte)offsets.Average(offset => pixels[offset + 1]),
            (byte)offsets.Average(offset => pixels[offset + 2])
        );
    }

    private static void ClearEdgeConnectedBackground(
        byte[] pixels,
        int width,
        int height,
        int stride,
        (byte B, byte G, byte R) background
    )
    {
        bool[] queued = new bool[width * height];
        var queue = new Queue<int>();
        bool IsBackground(int index)
        {
            int offset = index / width * stride + index % width * 4;
            int blue = pixels[offset] - background.B;
            int green = pixels[offset + 1] - background.G;
            int red = pixels[offset + 2] - background.R;
            return pixels[offset + 3] > 0 && blue * blue + green * green + red * red <= 55 * 55;
        }
        bool TouchesTransparentEdge(int x, int y)
        {
            if (x == 0 || y == 0 || x == width - 1 || y == height - 1)
                return true;
            foreach ((int X, int Y) neighbor in new[]
                     {
                         (x - 1, y),
                         (x + 1, y),
                         (x, y - 1),
                         (x, y + 1),
                     })
            {
                int offset = neighbor.Y * stride + neighbor.X * 4;
                if (pixels[offset + 3] == 0)
                    return true;
            }
            return false;
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int index = y * width + x;
            if (IsBackground(index) && TouchesTransparentEdge(x, y))
            {
                queued[index] = true;
                queue.Enqueue(index);
            }
        }
        while (queue.Count > 0)
        {
            int index = queue.Dequeue();
            int x = index % width;
            int y = index / width;
            pixels[y * stride + x * 4 + 3] = 0;
            foreach ((int X, int Y) neighbor in new[]
                     {
                         (x - 1, y),
                         (x + 1, y),
                         (x, y - 1),
                         (x, y + 1),
                     })
            {
                if (neighbor.X < 0 || neighbor.Y < 0 || neighbor.X >= width || neighbor.Y >= height)
                    continue;
                int neighborIndex = neighbor.Y * width + neighbor.X;
                if (queued[neighborIndex] || !IsBackground(neighborIndex))
                    continue;
                queued[neighborIndex] = true;
                queue.Enqueue(neighborIndex);
            }
        }
    }

    public AvatarExportMetadata Export(
        AvatarProject project,
        IReadOnlyDictionary<string, BitmapSource> sources,
        string folder
    )
    {
        Directory.CreateDirectory(folder);
        Dictionary<AvatarPartType, double?> existingOffsets = ReadExistingOffsets(folder);
        var metadata = new AvatarExportMetadata
        {
            Name = project.Name,
            SourceImage = project.SourceImagePath,
        };
        foreach (var definition in project.Parts.Values.OrderBy(x => x.ZOrder))
        {
            string sourcePath = string.IsNullOrWhiteSpace(definition.SourceImagePath)
                ? project.SourceImagePath
                : definition.SourceImagePath;
            if (!sources.TryGetValue(sourcePath, out var source))
                continue;
            var extracted = Extract(source, definition);
            if (extracted == null)
                continue;
            string filename = $"{definition.Name}.png";
            using var stream = File.Create(Path.Combine(folder, filename));
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(extracted.Bitmap));
            encoder.Save(stream);
            if (!Enum.TryParse(definition.Name, out AvatarPartType avatarPartType))
            {
                continue;
            }
            metadata.Parts.Add(
                new()
                {
                    PartType = avatarPartType,
                    PngFilename = filename,
                    SourceImage = sourcePath,
                    OriginalX = extracted.X,
                    OriginalY = extracted.Y,
                    Width = extracted.Bitmap.PixelWidth,
                    Height = extracted.Bitmap.PixelHeight,
                    PivotX = extracted.PivotX,
                    PivotY = extracted.PivotY,
                    EndJointX = definition.EndJointSourceX - extracted.X,
                    EndJointY = definition.EndJointSourceY - extracted.Y,
                    HasEndJoint = definition.HasEndJoint,
                    Offset = existingOffsets.GetValueOrDefault(avatarPartType),
                    InitialAngle = definition.InitialAngle,
                    ZOrder = definition.ZOrder,
                }
            );
        }
        File.WriteAllText(
            Path.Combine(folder, "avatar.json"),
            JsonSerializer.Serialize(metadata, AvatarProject.JsonOptions)
        );
        return metadata;
    }

    private static Dictionary<AvatarPartType, double?> ReadExistingOffsets(string folder)
    {
        string metadataPath = Path.Combine(folder, "avatar.json");
        if (!File.Exists(metadataPath))
        {
            return new Dictionary<AvatarPartType, double?>();
        }
        try
        {
            AvatarExportMetadata? metadata = JsonSerializer.Deserialize<AvatarExportMetadata>(
                File.ReadAllText(metadataPath),
                AvatarProject.JsonOptions
            );
            return metadata?.Parts.ToDictionary(
                part => part.PartType,
                part => part.Offset
            ) ?? new Dictionary<AvatarPartType, double?>();
        }
        catch (JsonException)
        {
            return new Dictionary<AvatarPartType, double?>();
        }
    }

    private static bool Contains(AvatarPartDefinition definition, double x, double y)
    {
        var polygon = definition.Polygon;
        var center = SelectionCenter(definition);
        (x, y) = RotatePoint(x, y, center.X, center.Y, -definition.SelectionRotationDegrees);
        if (definition.SelectionShape == AvatarSelectionShape.Rectangle)
            return x >= polygon.Min(p => p.X)
                && x <= polygon.Max(p => p.X)
                && y >= polygon.Min(p => p.Y)
                && y <= polygon.Max(p => p.Y);
        if (definition.SelectionShape == AvatarSelectionShape.Ellipse)
        {
            double x0 = polygon.Min(p => p.X),
                x1 = polygon.Max(p => p.X),
                y0 = polygon.Min(p => p.Y),
                y1 = polygon.Max(p => p.Y),
                rx = (x1 - x0) / 2,
                ry = (y1 - y0) / 2;
            if (rx <= 0 || ry <= 0)
                return false;
            double cx = (x0 + x1) / 2,
                cy = (y0 + y1) / 2;
            return Math.Pow((x - cx) / rx, 2) + Math.Pow((y - cy) / ry, 2) <= 1;
        }
        bool inside = false;
        for (int i = 0, j = polygon.Count - 1; i < polygon.Count; j = i++)
            if (
                (polygon[i].Y > y) != (polygon[j].Y > y)
                && x
                    < (polygon[j].X - polygon[i].X)
                        * (y - polygon[i].Y)
                        / (polygon[j].Y - polygon[i].Y)
                        + polygon[i].X
            )
                inside = !inside;
        return inside;
    }

    private static List<AvatarPoint> RotatedBoundsPoints(AvatarPartDefinition definition)
    {
        var polygon = definition.Polygon;
        double minX = polygon.Min(p => p.X),
            maxX = polygon.Max(p => p.X),
            minY = polygon.Min(p => p.Y),
            maxY = polygon.Max(p => p.Y);
        IEnumerable<AvatarPoint> points =
            definition.SelectionShape == AvatarSelectionShape.Polygon
                ? polygon
                : [new(minX, minY), new(maxX, minY), new(maxX, maxY), new(minX, maxY)];
        var center = SelectionCenter(definition);
        return points
            .Select(point =>
            {
                var rotated = RotatePoint(
                    point.X,
                    point.Y,
                    center.X,
                    center.Y,
                    definition.SelectionRotationDegrees
                );
                return new AvatarPoint(rotated.X, rotated.Y);
            })
            .ToList();
    }

    private static AvatarPoint SelectionCenter(AvatarPartDefinition definition)
    {
        if (definition.SelectionShape != AvatarSelectionShape.Polygon)
            return new(
                (definition.Polygon.Min(p => p.X) + definition.Polygon.Max(p => p.X)) / 2,
                (definition.Polygon.Min(p => p.Y) + definition.Polygon.Max(p => p.Y)) / 2
            );
        double twiceArea = 0,
            xTotal = 0,
            yTotal = 0;
        for (int index = 0; index < definition.Polygon.Count; index++)
        {
            AvatarPoint first = definition.Polygon[index];
            AvatarPoint second = definition.Polygon[(index + 1) % definition.Polygon.Count];
            double cross = first.X * second.Y - second.X * first.Y;
            twiceArea += cross;
            xTotal += (first.X + second.X) * cross;
            yTotal += (first.Y + second.Y) * cross;
        }
        if (Math.Abs(twiceArea) < .001)
            return new(
                definition.Polygon.Average(point => point.X),
                definition.Polygon.Average(point => point.Y)
            );
        return new(xTotal / (3 * twiceArea), yTotal / (3 * twiceArea));
    }

    private static (double X, double Y) RotatePoint(
        double x,
        double y,
        double centerX,
        double centerY,
        double angleDegrees
    )
    {
        double radians = angleDegrees * Math.PI / 180,
            cosine = Math.Cos(radians),
            sine = Math.Sin(radians),
            dx = x - centerX,
            dy = y - centerY;
        return (centerX + dx * cosine - dy * sine, centerY + dx * sine + dy * cosine);
    }
}
