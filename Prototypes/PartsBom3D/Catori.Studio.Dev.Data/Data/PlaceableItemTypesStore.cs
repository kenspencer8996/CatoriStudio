using System.Text.Json;

namespace Catori.Studio.Dev.Data.Data;

public sealed class PlaceableItemTypesStore
{
    private readonly MasterPlaceableItemsStore catalog;
    private string FilePath => Path.Combine(catalog.DirectoryPath, "PlaceableItemTypes.json");

    public PlaceableItemTypesStore(MasterPlaceableItemsStore catalog)
    {
        this.catalog = catalog;
    }

    public List<string> Load()
    {
        string[] defaults = ["Backpack", "Handbag", "Chair"];
        var saved = File.Exists(FilePath)
            ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(FilePath)) ?? [] : [];
        return defaults.Concat(saved).Concat(catalog.Load().Items.Select(item => item.ItemType))
            .Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public void Remember(string itemType)
    {
        if (string.IsNullOrWhiteSpace(itemType))
        {
            return;
        }
        var types = Load();
        if (!types.Contains(itemType.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            types.Add(itemType.Trim());
        }
        Directory.CreateDirectory(catalog.DirectoryPath);
        string temporary = FilePath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(types.OrderBy(value => value, StringComparer.OrdinalIgnoreCase)));
        File.Move(temporary, FilePath, true);
    }
}
