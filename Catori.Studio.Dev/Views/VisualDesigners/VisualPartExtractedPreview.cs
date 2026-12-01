using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Catori.Studio.Dev.Views.VisualDesigners;

namespace ViewDesignerTool.Views;

public static class VisualPartExtractedPreview
{
    public static BitmapSource Create(
        BitmapSource canvas,
        IEnumerable<AvatarPartDefinition> parts,
        IReadOnlyDictionary<string, BitmapSource> cleanedParts)
    {
        var drawing = new DrawingVisual();
        using (DrawingContext context = drawing.RenderOpen())
        {
            foreach (AvatarPartDefinition part in parts.OrderBy(part => part.ZOrder))
            {
                if (!cleanedParts.TryGetValue(part.Name, out BitmapSource? bitmap))
                {
                    continue;
                }
                context.DrawImage(bitmap, new Rect(part.OriginalX, part.OriginalY, bitmap.PixelWidth, bitmap.PixelHeight));
            }
        }
        var preview = new RenderTargetBitmap(canvas.PixelWidth, canvas.PixelHeight, 96, 96, PixelFormats.Pbgra32);
        preview.Render(drawing);
        preview.Freeze();
        return preview;
    }
}
