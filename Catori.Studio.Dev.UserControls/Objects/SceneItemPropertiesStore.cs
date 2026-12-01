using System.IO;
using System.Text.Json;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneItemPropertiesStore
{
    internal static string GetPath(MasterPlaceableItemsStore store, long sceneId, int itemId)
    {
        if (sceneId <= 0 || itemId <= 0)
        {
            throw new InvalidOperationException("A saved scene and catalog item are required.");
        }
        return Path.Combine(store.DirectoryPath, "SceneItemProperties", sceneId.ToString(), itemId + ".json");
    }

    public static PlaceableItemEntity Load(MasterPlaceableItemsStore store, long sceneId, PlaceableItemEntity source)
    {
        var item = MasterPlaceableItemsStore.CopyItem(source);
        if (sceneId <= 0)
        {
            return item;
        }
        string path = GetPath(store, sceneId, source.ItemDefinitionId);
        if (File.Exists(path))
        {
            var saved = JsonSerializer.Deserialize<PlaceableItemEntity>(File.ReadAllText(path))
                ?? throw new InvalidDataException("Invalid scene item properties.");
            item.ItemName = saved.ItemName;
            item.Description = saved.Description;
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.TryGetProperty(nameof(item.ItemType), out _))
            {
                item.ItemType = saved.ItemType;
            }
            if (document.RootElement.TryGetProperty(nameof(item.Tags), out _))
            {
                item.Tags = saved.Tags;
            }
            if (document.RootElement.TryGetProperty(nameof(item.ShelfWidth), out _))
            {
                item.ShelfWidth = saved.ShelfWidth;
            }
            if (document.RootElement.TryGetProperty(nameof(item.ShelfHeight), out _))
            {
                item.ShelfHeight = saved.ShelfHeight;
            }
            if (document.RootElement.TryGetProperty(nameof(item.PlacedWidth), out _))
            {
                item.PlacedWidth = saved.PlacedWidth;
            }
            if (document.RootElement.TryGetProperty(nameof(item.PlacedHeight), out _))
            {
                item.PlacedHeight = saved.PlacedHeight;
            }
            if (document.RootElement.TryGetProperty(nameof(item.PlacedSize), out _))
            {
                item.PlacedSize = saved.PlacedSize;
            }
            if (document.RootElement.TryGetProperty(nameof(item.PlacedImagePath), out _))
            {
                item.PlacedImagePath = saved.PlacedImagePath;
            }
            if (document.RootElement.TryGetProperty(nameof(item.PlacementTargetType), out _))
            {
                item.PlacementTargetType = saved.PlacementTargetType;
            }
            if (!string.IsNullOrWhiteSpace(saved.SceneImagePath))
            {
                item.SceneImagePath = saved.SceneImagePath;
                item.ImagePath = saved.SceneImagePath;
            }
            item.Price = saved.Price;
            item.Quantity = saved.Quantity;
            item.Weight = saved.Weight;
        }
        return item;
    }

    public static void Save(MasterPlaceableItemsStore store, long sceneId, PlaceableItemEntity item)
    {
        string path = GetPath(store, sceneId, item.ItemDefinitionId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(item));
        File.Move(temporary, path, true);
    }
}
