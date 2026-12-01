using Catori.Studio.Dev.Data.Data;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class PlacementItemContainerPolicy
{
    public static bool IsContainer(string? itemType, string itemName)
    {
        string type = itemType?.Trim() ?? string.Empty;
        if (type.Length == 0)
        {
            type = itemName;
        }
        return type.StartsWith("Backpack", StringComparison.OrdinalIgnoreCase)
            || type.StartsWith("Bag", StringComparison.OrdinalIgnoreCase)
            || type.StartsWith("Handbag", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsCatalogContainer(string itemName)
    {
        var item = new MasterPlaceableItemsStore().Load().Items
            .FirstOrDefault(entry => string.Equals(entry.ItemName, itemName, StringComparison.OrdinalIgnoreCase));
        return IsContainer(item?.ItemType, itemName);
    }
}
