using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed class PlacementItemFilter
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Tags { get; set; } = "";
    public string ItemType { get; set; } = "";
    public double? ShelfWidth { get; set; }
    public double? ShelfHeight { get; set; }
    public double? PlacedWidth { get; set; }
    public double? PlacedHeight { get; set; }
    public decimal? Price { get; set; }
    public int? Quantity { get; set; }
    public int? Weight { get; set; }

    public bool IsActive => !string.IsNullOrWhiteSpace(Name) || !string.IsNullOrWhiteSpace(Description)
        || !string.IsNullOrWhiteSpace(Tags) || !string.IsNullOrWhiteSpace(ItemType)
        || Price.HasValue || Quantity.HasValue || Weight.HasValue
        || ShelfWidth.HasValue || ShelfHeight.HasValue || PlacedWidth.HasValue || PlacedHeight.HasValue;

    public bool Matches(PlaceableItemEntity item)
    {
        return Contains(item.ItemName, Name) && Contains(item.Description, Description)
            && Contains(item.ItemType, ItemType)
            && Tags.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .All(tag => Contains(item.Tags, tag))
            && (!ShelfWidth.HasValue || item.ShelfWidth == ShelfWidth.Value)
            && (!ShelfHeight.HasValue || item.ShelfHeight == ShelfHeight.Value)
            && (!PlacedWidth.HasValue || item.PlacedWidth == PlacedWidth.Value)
            && (!PlacedHeight.HasValue || item.PlacedHeight == PlacedHeight.Value)
            && (!Price.HasValue || item.Price == Price.Value)
            && (!Quantity.HasValue || item.Quantity == Quantity.Value)
            && (!Weight.HasValue || item.Weight == Weight.Value);
    }

    private static bool Contains(string? value, string filter)
    {
        return (value ?? "").Contains(filter.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
