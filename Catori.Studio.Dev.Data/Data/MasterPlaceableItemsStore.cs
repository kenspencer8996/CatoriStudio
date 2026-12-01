using System.Text.Json;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.Data.Data;

public sealed class MasterPlaceableItemsStore
{
    private readonly JsonSerializerOptions options = new() { WriteIndented = true };
    public string DirectoryPath { get; }
    public string FilePath => Path.Combine(DirectoryPath, "MasterPlaceableItemsCollection.json");

    public MasterPlaceableItemsStore(string? directoryPath = null)
    {
        DirectoryPath = Path.GetFullPath(directoryPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Catori.Studio.Dev"));
    }

    public MasterPlaceableItemsCollection Load()
    {
        if (!File.Exists(FilePath))
        {
            return new MasterPlaceableItemsCollection();
        }
        var collection = JsonSerializer.Deserialize<MasterPlaceableItemsCollection>(File.ReadAllText(FilePath), options)
            ?? throw new InvalidDataException("The master item catalog is empty or invalid.");
        Validate(collection);
        return collection;
    }

    public void Save(MasterPlaceableItemsCollection collection)
    {
        Validate(collection);
        Directory.CreateDirectory(DirectoryPath);
        string temporaryPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(collection, options));
            if (File.Exists(FilePath))
            {
                File.Replace(temporaryPath, FilePath, FilePath + ".bak");
            }
            else
            {
                File.Move(temporaryPath, FilePath);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    public static PlaceableItemEntity CopyItem(PlaceableItemEntity item)
    {
        return JsonSerializer.Deserialize<PlaceableItemEntity>(JsonSerializer.Serialize(item))!;
    }

    public string ImportImage(string sourcePath)
    {
        string extension = Path.GetExtension(sourcePath).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".bmp" or ".gif" or ".tif" or ".tiff"))
        {
            throw new ArgumentException("Choose a PNG, JPEG, BMP, GIF or TIFF image.");
        }
        string imageDirectory = Path.Combine(DirectoryPath, "MasterPlaceableItems", "Images");
        Directory.CreateDirectory(imageDirectory);
        string fileName = Guid.NewGuid().ToString("N") + extension;
        File.Copy(sourcePath, Path.Combine(imageDirectory, fileName));
        return Path.Combine("MasterPlaceableItems", "Images", fileName);
    }

    public string ResolvePath(string path)
    {
        return Path.IsPathRooted(path) ? Path.GetFullPath(path) : Path.GetFullPath(Path.Combine(DirectoryPath, path));
    }

    public static void Validate(MasterPlaceableItemsCollection collection)
    {
        if (collection.SchemaVersion != 1 || collection.Items == null || collection.NextItemDefinitionId < 1)
        {
            throw new InvalidDataException("The master item catalog has an unsupported version or invalid structure.");
        }
        var ids = new HashSet<int>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in collection.Items)
        {
            if (item == null || item.ItemDefinitionId < 1 || !ids.Add(item.ItemDefinitionId)
                || string.IsNullOrWhiteSpace(item.ItemName)
                || !names.Add(item.ItemName) || string.IsNullOrWhiteSpace(item.ImagePath)
                || item.Price < 0 || item.Quantity < 1 || item.Weight < 1
                || new[] { item.ShelfWidth, item.ShelfHeight, item.PlacedWidth, item.PlacedHeight }.Any(size => !double.IsFinite(size) || size < 0))
            {
                throw new InvalidDataException("Items require unique IDs and nonblank names, an image, a non-negative price, positive quantity/weight, and non-negative finite display sizes.");
            }
        }
        if (ids.Count > 0 && collection.NextItemDefinitionId <= ids.Max())
        {
            throw new InvalidDataException("The next master item ID must be greater than existing IDs.");
        }
    }
}
