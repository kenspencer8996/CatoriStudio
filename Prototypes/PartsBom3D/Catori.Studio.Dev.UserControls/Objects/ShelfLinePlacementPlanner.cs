using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class ShelfLinePlacementPlanner
{
    public static List<StoreContentPlacement> Plan(IReadOnlyList<PlaceableItemEntity> items, Rect region)
    {
        var result = new List<StoreContentPlacement>();
        if (items.Count == 0)
        {
            return result;
        }
        const double padding = 6;
        const double minimumGap = 8;
        double availableWidth = region.Width - padding * 2;
        double availableHeight = region.Height - padding * 2;
        if (region.IsEmpty || !double.IsFinite(availableWidth) || !double.IsFinite(availableHeight)
            || availableWidth <= 0 || availableHeight <= 0)
        {
            throw new InvalidOperationException("The shelf needs a usable width and height before products can be distributed.");
        }
        var sizes = new List<Size>();
        foreach (var item in items)
        {
            using var stream = File.OpenRead(item.ImagePath);
            var image = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            double height = Math.Min(80, availableHeight);
            double width = height * image.PixelWidth / image.PixelHeight;
            sizes.Add(CatoriUCLibrary.Objects.PersonItems.ItemDisplaySizing.Fit(new Size(width, height), item.ShelfWidth, item.ShelfHeight));
        }
        double bestScale = 0;
        int columns = items.Count;
        for (int candidateColumns = items.Count; candidateColumns >= 1; candidateColumns--)
        {
            var rows = sizes.Chunk(candidateColumns).ToList();
            double rowGap = Math.Min(minimumGap, availableHeight / (rows.Count * 2));
            double scale = Math.Min(1, (availableHeight - rowGap * (rows.Count - 1)) / rows.Sum(row => row.Max(size => size.Height)));
            foreach (var row in rows)
            {
                double gap = Math.Min(minimumGap, availableWidth / (row.Length * 2));
                scale = Math.Min(scale, (availableWidth - gap * (row.Length - 1)) / row.Sum(size => size.Width));
            }
            if (scale > bestScale + .000001)
            {
                bestScale = scale;
                columns = candidateColumns;
            }
        }
        sizes = sizes.Select(size => new Size(size.Width * bestScale, size.Height * bestScale)).ToList();
        int rowCount = (int)Math.Ceiling((double)items.Count / columns);
        double verticalGap = Math.Min(minimumGap, availableHeight / (rowCount * 2));
        double bottom = region.Bottom - padding;
        for (int start = 0; start < items.Count; start += columns)
        {
            int count = Math.Min(columns, items.Count - start);
            var row = sizes.Skip(start).Take(count).ToList();
            double totalWidth = row.Sum(size => size.Width);
            double fittedGap = Math.Min(minimumGap, availableWidth / (count * 2));
            double spacing = (availableWidth - totalWidth) / (count + 1);
            double gap = Math.Max(fittedGap, spacing);
            double occupiedWidth = totalWidth + gap * (count - 1);
            double x = region.Left + padding + (availableWidth - occupiedWidth) / 2;
            for (int offset = 0; offset < count; offset++)
            {
                Size size = row[offset];
                result.Add(new StoreContentPlacement(items[start + offset],
                    new Rect(x, bottom - size.Height, size.Width, size.Height)));
                x += size.Width + gap;
            }
            bottom -= row.Max(size => size.Height) + verticalGap;
        }
        return result;
    }
}


