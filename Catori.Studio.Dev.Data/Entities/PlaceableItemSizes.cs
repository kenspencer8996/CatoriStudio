namespace Catori.Studio.Dev.Data.Entities;

public static class PlaceableItemSizes
{
    public static double Read(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }
        if (!double.TryParse(text, out double value) || !double.IsFinite(value) || value < 0)
        {
            throw new ArgumentException("Sizes must be positive numbers, or blank/zero for automatic sizing.");
        }
        return value;
    }

    public static void Apply(PlaceableItemBaseEntity item, string shelfWidth, string shelfHeight, string placedWidth, string placedHeight)
    {
        double sw = Read(shelfWidth);
        double sh = Read(shelfHeight);
        double pw = Read(placedWidth);
        double ph = Read(placedHeight);
        item.ShelfWidth = sw;
        item.ShelfHeight = sh;
        item.PlacedWidth = pw;
        item.PlacedHeight = ph;
    }
}
