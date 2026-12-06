using System.Windows;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class StoreContentPlanner
{
    public static List<StoreContentPlacement> Plan(PlaceableItemCollection collection, Rect region)
    {
        if (region.Width <= 0 || region.Height <= 0)
        {
            throw new ArgumentException("Draw a destination with a positive width and height.");
        }
        if (collection.Mode == ModeType.Empty)
        {
            return [];
        }
        if (collection.Items.Count == 0)
        {
            throw new ArgumentException("Add at least one item to the contents pool.");
        }
        if (collection.Items.Any(item => item.Weight < 1 || item.Quantity < 1))
        {
            throw new ArgumentException("Weights and quantities must be positive whole numbers.");
        }
        var chosen = new List<PlaceableItemEntity>();
        if (collection.Mode == ModeType.Fixed)
        {
            foreach (var item in collection.Items.OrderBy(item => item.PlacementOrder))
            {
                if ((long)chosen.Count + item.Quantity > 100)
                {
                    throw new ArgumentException("Maximum: 100 items per destination.");
                }
                chosen.AddRange(Enumerable.Repeat(item, item.Quantity));
            }
        }
        else
        {
            if (collection.MinimumCount < 0 || collection.MaximumCount < collection.MinimumCount || collection.MaximumCount > 100)
            {
                throw new ArgumentException("Enter a minimum and maximum between 0 and 100, with maximum at least minimum.");
            }
            var pool = collection.AllowDuplicates ? collection.Items.ToList()
                : collection.Items.GroupBy(item => (item.ItemDefinitionId, item.ImagePath)).Select(group => group.First()).ToList();
            if (!collection.AllowDuplicates && collection.MinimumCount > pool.Count)
            {
                throw new ArgumentException("The pool needs more items to satisfy the minimum without duplicates.");
            }
            var random = new Random(collection.Seed);
            int count = random.Next(collection.MinimumCount, collection.MaximumCount + 1);
            if (!collection.AllowDuplicates)
            {
                count = Math.Min(count, pool.Count);
            }
            for (int index = 0; index < count; index++)
            {
                long total = pool.Sum(item => (long)item.Weight);
                long ticket = random.NextInt64(total);
                var selected = pool[0];
                foreach (var item in pool)
                {
                    ticket -= item.Weight;
                    if (ticket < 0)
                    {
                        selected = item;
                        break;
                    }
                }
                if ((long)chosen.Count + selected.Quantity > 100)
                {
                    throw new ArgumentException("Maximum: 100 items per destination, including quantities from random selections.");
                }
                chosen.AddRange(Enumerable.Repeat(selected, selected.Quantity));
                if (!collection.AllowDuplicates)
                {
                    pool.Remove(selected);
                }
            }
        }
        var result = new List<StoreContentPlacement>();
        if (chosen.Count == 0)
        {
            return result;
        }
        if (collection.UseShelfLineLayout)
        {
            return ShelfLinePlacementPlanner.Plan(chosen, region);
        }
        int columns = collection.DestinationType == "Rack" ? chosen.Count
            : Math.Clamp((int)Math.Ceiling(Math.Sqrt(chosen.Count * region.Width / region.Height)), 1, chosen.Count);
        int rows = (int)Math.Ceiling((double)chosen.Count / columns);
        double cellWidth = region.Width / columns;
        double cellHeight = region.Height / rows;
        for (int index = 0; index < chosen.Count; index++)
        {
            double width = cellWidth * .85;
            double height = cellHeight * .85;
            double ratio = .9;
            width = Math.Min(width, height * ratio);
            height = Math.Min(height, width / ratio);
            var configured = CatoriUCLibrary.Objects.PersonItems.ItemDisplaySizing.Fit(new Size(width, height), chosen[index].ShelfWidth, chosen[index].ShelfHeight);
            double fit = Math.Min(1, Math.Min(cellWidth * .85 / configured.Width, cellHeight * .85 / configured.Height));
            width = configured.Width * fit;
            height = configured.Height * fit;
            double x = region.X + index % columns * cellWidth + (cellWidth - width) / 2;
            double y = collection.DestinationType == "Rack" ? region.Y + cellHeight * .075
                : region.Y + index / columns * cellHeight + (cellHeight - height) / 2;
            result.Add(new StoreContentPlacement(chosen[index], new Rect(x, y, width, height)));
        }
        return result;
    }
}


