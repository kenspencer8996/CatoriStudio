using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CatoriInterfaces.AvatarOutfits;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StoreGarmentThumbnail
{
    public static void Save(AvatarOutfit outfit, string destination)
    {
        var layers = new List<(BitmapSource Image, Rect Bounds, int Order)>();
        foreach (AvatarGarment garment in outfit.Garments)
        {
            string? folder = Path.GetDirectoryName(garment.Layers.FirstOrDefault()?.ImagePath);
            string templatePath = Path.Combine(folder ?? "", "template.visualparts.json");
            using JsonDocument? template = File.Exists(templatePath) ? JsonDocument.Parse(File.ReadAllText(templatePath)) : null;
            foreach (AvatarClothingLayer layer in garment.Layers)
            {
                using var stream = File.OpenRead(layer.ImagePath);
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                var bounds = new Rect(0, 0, image.PixelWidth, image.PixelHeight);
                string partName = layer.PartName switch
                {
                    "LeftForearm" => "LeftLowerArm",
                    "RightForearm" => "RightLowerArm",
                    "LeftThigh" => "LeftUpperLeg",
                    "RightThigh" => "RightUpperLeg",
                    _ => layer.PartName,
                };
                if (template != null && template.RootElement.TryGetProperty("Parts", out JsonElement parts)
                    && parts.TryGetProperty(partName, out JsonElement part))
                {
                    double width = part.GetProperty("Width").GetDouble();
                    double height = part.GetProperty("Height").GetDouble();
                    bounds = new Rect(
                        part.GetProperty("OriginalX").GetDouble() + layer.OffsetXRatio * width,
                        part.GetProperty("OriginalY").GetDouble() + layer.OffsetYRatio * height,
                        width * layer.WidthRatio, height * layer.HeightRatio);
                }
                layers.Add((image, bounds, layer.LayerOrder));
            }
        }
        if (layers.Count == 0)
        {
            throw new InvalidDataException("The outfit has no clothing artwork to display.");
        }
        Rect extent = Rect.Empty;
        foreach (var layer in layers)
        {
            extent.Union(layer.Bounds);
        }
        var drawing = new DrawingVisual();
        using (DrawingContext context = drawing.RenderOpen())
        {
            foreach (var layer in layers.OrderBy(layer => layer.Order))
            {
                Rect bounds = layer.Bounds;
                bounds.Offset(-extent.X, -extent.Y);
                context.DrawImage(layer.Image, bounds);
            }
        }
        var bitmap = new RenderTargetBitmap(Math.Max(1, (int)Math.Ceiling(extent.Width)),
            Math.Max(1, (int)Math.Ceiling(extent.Height)), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(destination);
        encoder.Save(output);
        outfit.ThumbnailImage = destination;
    }
}
