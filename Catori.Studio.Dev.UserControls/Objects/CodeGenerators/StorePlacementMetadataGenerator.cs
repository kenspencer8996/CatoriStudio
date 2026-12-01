using System.Text.Json;
using System.Text.Json.Nodes;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class StorePlacementMetadataGenerator
{
    public static string Apply(string json, PlaceableItemEntity? catalog, PlaceableItemEntity? placement, JsonElement? snapshot, string? gameFolder)
    {
        var result = JsonNode.Parse(json)!.AsObject();
        string image = catalog?.PlacedImagePath ?? "";
        string target = catalog?.PlacementTargetType ?? "";
        if (snapshot is JsonElement saved && placement != null)
        {
            if (saved.TryGetProperty(nameof(placement.PlacedImagePath), out _))
            {
                image = placement.PlacedImagePath;
            }
            if (saved.TryGetProperty(nameof(placement.PlacementTargetType), out _))
            {
                target = placement.PlacementTargetType;
            }
        }
        if (!string.IsNullOrWhiteSpace(image) && gameFolder != null)
        {
            string path = new MasterPlaceableItemsStore().ResolvePath(image);
            string exported = StorePersonItemAssetExporter.ExportImage(path, "PlacedImage", gameFolder);
            image = JsonNode.Parse(exported)!["ImagePath"]!.GetValue<string>();
        }
        result[nameof(PlaceableItemEntity.PlacedImagePath)] = image;
        result[nameof(PlaceableItemEntity.PlacementTargetType)] = target;
        result[nameof(PlaceableItemEntity.PlacedSize)] = new JsonObject
        {
            [nameof(PlaceableItemSize.Width)] = result["PlacedWidth"]?.DeepClone() ?? JsonValue.Create(0),
            [nameof(PlaceableItemSize.Height)] = result["PlacedHeight"]?.DeepClone() ?? JsonValue.Create(0)
        };
        return result.ToJsonString();
    }
}
