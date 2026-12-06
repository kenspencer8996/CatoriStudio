using System.IO;
using System.Windows.Media.Imaging;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace ViewDesignerTool.Services;

public sealed class MasterPlaceableItemsFolderImporter
{
    private readonly MasterPlaceableItemsStore store;
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff"
    };

    public MasterPlaceableItemsFolderImporter(MasterPlaceableItemsStore store)
    {
        this.store = store;
    }

    public MasterPlaceableItemsImportResult Import(string folderPath, bool includeSubfolders)
    {
        string folder = Path.GetFullPath(folderPath);
        var files = Directory.EnumerateFiles(folder, "*", new EnumerationOptions
        {
            RecurseSubdirectories = includeSubfolders,
            IgnoreInaccessible = false,
            AttributesToSkip = FileAttributes.ReparsePoint
        }).Where(path => ImageExtensions.Contains(Path.GetExtension(path)))
            .Select(Path.GetFullPath).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();
        var collection = store.Load();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new HashSet<string>(collection.Items.Select(item => item.ItemName), StringComparer.OrdinalIgnoreCase);
        foreach (var item in collection.Items)
        {
            paths.Add(store.ResolvePath(item.ImagePath));
            if (!string.IsNullOrWhiteSpace(item.SourceImagePath))
            {
                paths.Add(store.ResolvePath(item.SourceImagePath));
            }
        }
        var result = new MasterPlaceableItemsImportResult();
        var copiedImages = new List<string>();
        try
        {
            foreach (string path in files)
            {
                if (paths.Contains(path))
                {
                    result.Skipped++;
                    continue;
                }
                string? copiedImage = null;
                try
                {
                    ValidateImage(path);
                    int id = collection.NextItemDefinitionId;
                    int nextId = checked(id + 1);
                    string name = CreateUniqueName(path, names);
                    copiedImage = store.ImportImage(path);
                    copiedImages.Add(copiedImage);
                    collection.Items.Add(new PlaceableItemEntity
                    {
                        ItemDefinitionId = id,
                        ItemName = name,
                        ImagePath = copiedImage,
                        SourceImagePath = path
                    });
                    collection.NextItemDefinitionId = nextId;
                    names.Add(name);
                    paths.Add(path);
                    result.Added++;
                }
                catch (Exception exception)
                {
                    StudioFileLogger.WriteException("Import master item image: " + path, exception);
                    result.Errors.Add(path + ": " + exception.Message);
                    if (copiedImage != null)
                    {
                        RemoveCopy(copiedImage);
                        copiedImages.Remove(copiedImage);
                    }
                }
            }
            if (result.Added > 0)
            {
                store.Save(collection);
            }
            return result;
        }
        catch
        {
            foreach (string image in copiedImages)
            {
                RemoveCopy(image);
            }
            throw;
        }
    }

    private static string CreateUniqueName(string path, HashSet<string> names)
    {
        string basis = Path.GetFileNameWithoutExtension(path);
        if (string.IsNullOrWhiteSpace(basis))
        {
            basis = "Item";
        }
        string name = basis;
        int suffix = 2;
        while (names.Contains(name))
        {
            name = basis + "_" + suffix++;
        }
        return name;
    }

    private static void ValidateImage(string path)
    {
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count == 0 || decoder.Frames[0].PixelWidth < 1 || decoder.Frames[0].PixelHeight < 1)
        {
            throw new InvalidDataException("The image has no usable frames.");
        }
    }

    private void RemoveCopy(string path)
    {
        try
        {
            File.Delete(store.ResolvePath(path));
        }
        catch (Exception exception)
        {
            StudioFileLogger.WriteException("Remove unused folder import image: " + path, exception);
        }
    }
}
