using System.IO;
using System.Text.Json;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using CatoriUCLibrary.Objects.PersonItems;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class MasterPlacementItemResolver
{
    public static PlaceableItemEntity Resolve(PlaceableItemEntity source, MasterPlaceableItemsStore store, bool createDefinition)
    {
        var item = MasterPlaceableItemsStore.CopyItem(source);
        item.ImagePath = store.ResolvePath(item.ImagePath);
        if (!string.IsNullOrWhiteSpace(item.PlacedImagePath))
        {
            item.PlacedImagePath = store.ResolvePath(item.PlacedImagePath);
        }
        if (!File.Exists(item.ImagePath))
        {
            throw new FileNotFoundException("Item image is missing: " + item.ItemName, item.ImagePath);
        }
        return item;
    }
}
