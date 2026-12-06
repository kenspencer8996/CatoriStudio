using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed class PlaceableItemChanges
{
    public string? ItemType { get; set; }
    public string? PlacementTargetType { get; set; }
    public string? Tags { get; set; }
    public string? Description { get; set; }
    public decimal? Price { get; set; }
    public int? Quantity { get; set; }
    public int? Weight { get; set; }
    public double? ShelfWidth { get; set; }
    public double? ShelfHeight { get; set; }
    public double? PlacedWidth { get; set; }
    public double? PlacedHeight { get; set; }

    public bool HasChanges => PlacementTargetType != null || ItemType != null || Tags != null || Description != null || Price.HasValue || Quantity.HasValue
        || Weight.HasValue || ShelfWidth.HasValue || ShelfHeight.HasValue || PlacedWidth.HasValue || PlacedHeight.HasValue;

    public PlaceableItemEntity Apply(PlaceableItemEntity source)
    {
        var item = MasterPlaceableItemsStore.CopyItem(source);
        if (ItemType != null)
        {
            item.ItemType = ItemType;
        }
        if (PlacementTargetType != null)
        {
            item.PlacementTargetType = PlacementTargetType;
        }
        if (Tags != null)
        {
            item.Tags = Tags;
        }
        if (Description != null)
        {
            item.Description = Description;
        }
        item.Price = Price ?? item.Price;
        item.Quantity = Quantity ?? item.Quantity;
        item.Weight = Weight ?? item.Weight;
        item.ShelfWidth = ShelfWidth ?? item.ShelfWidth;
        item.ShelfHeight = ShelfHeight ?? item.ShelfHeight;
        item.PlacedWidth = PlacedWidth ?? item.PlacedWidth;
        item.PlacedHeight = PlacedHeight ?? item.PlacedHeight;
        return item;
    }
}
