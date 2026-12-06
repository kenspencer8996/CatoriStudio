using System.Text.Json;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using CatoriUCLibrary.Objects.PersonItems;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class StoreItemEconomyGenerator
{
    public static string Prepare(string json, long controlId, IEnumerable<SceneGeometryViewModel> geometry, string? gameFolder = null)
    {
        var item = JsonSerializer.Deserialize<PersonItem>(json)!;
        var catalog = new MasterPlaceableItemsStore().Load().Items.FirstOrDefault(entry => entry.ItemName == item.ItemName);
        if (catalog != null)
        {
            item.Price = catalog.Price;
            if (catalog.ShelfWidth > 0)
            {
                item.ShelfWidth = catalog.ShelfWidth;
            }
            if (catalog.ShelfHeight > 0)
            {
                item.ShelfHeight = catalog.ShelfHeight;
            }
            item.PlacedWidth = catalog.PlacedWidth;
            item.PlacedHeight = catalog.PlacedHeight;

            item.IsForSale = true;
        }
        PlaceableItemEntity? savedDeployment = null;
        JsonElement? savedDeploymentJson = null;
        foreach (var shelf in geometry.Where(entry => !string.IsNullOrWhiteSpace(entry.ItemDataJson)))
        {
            PlaceableItemCollection? contents;
            try
            {
                contents = JsonSerializer.Deserialize<PlaceableItemCollection>(shelf.ItemDataJson);
            }
            catch (JsonException)
            {
                continue;
            }
            if (contents?.GeneratedSceneItemIds?.Contains(controlId) != true)
            {
                continue;
            }
            var placement = contents.Items.FirstOrDefault(entry => entry.ItemName == item.ItemName);
            if (placement != null)
            {
                item.Price = placement.Price;
                using var snapshot = JsonDocument.Parse(shelf.ItemDataJson);
                var savedItem = snapshot.RootElement.GetProperty("Items").EnumerateArray()
                    .First(entry => entry.GetProperty("ItemName").GetString() == placement.ItemName);
                savedDeployment = placement;
                savedDeploymentJson = savedItem.Clone();
                if (savedItem.TryGetProperty(nameof(placement.PlacedSize), out _))
                {
                    item.PlacedWidth = placement.PlacedWidth;
                    item.PlacedHeight = placement.PlacedHeight;
                }
                if (savedItem.TryGetProperty(nameof(placement.ShelfWidth), out _) && placement.ShelfWidth > 0)
                {
                    item.ShelfWidth = placement.ShelfWidth;
                }
                if (savedItem.TryGetProperty(nameof(placement.ShelfHeight), out _) && placement.ShelfHeight > 0)
                {
                    item.ShelfHeight = placement.ShelfHeight;
                }
                if (savedItem.TryGetProperty(nameof(placement.PlacedWidth), out _))
                {
                    item.PlacedWidth = placement.PlacedWidth;
                }
                if (savedItem.TryGetProperty(nameof(placement.PlacedHeight), out _))
                {
                    item.PlacedHeight = placement.PlacedHeight;
                }

            }
            item.IsForSale = true;
            break;
        }
        if (item.Price < 0 || item.Price != decimal.Round(item.Price, 2))
        {
            throw new InvalidOperationException("Invalid purchase price for " + item.ItemName);
        }
        return StorePlacementMetadataGenerator.Apply(JsonSerializer.Serialize(item), catalog, savedDeployment, savedDeploymentJson, gameFolder);
    }
}
