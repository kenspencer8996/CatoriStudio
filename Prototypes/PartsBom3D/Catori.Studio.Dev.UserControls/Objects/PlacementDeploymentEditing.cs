using System.IO;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class PlacementDeploymentEditing
{
    public static string? Apply(PlaceableItemEntity item, string imagePath, string targetType, MasterPlaceableItemsStore store)
    {
        string path = imagePath.Trim();
        string? imported = null;
        if (!string.IsNullOrWhiteSpace(path))
        {
            string resolved = store.ResolvePath(path);
            if (!File.Exists(resolved))
            {
                throw new FileNotFoundException("The placed image is missing. Choose an image or clear the placed image field.", resolved);
            }
            if (Path.IsPathRooted(path))
            {
                string relative = Path.GetRelativePath(store.DirectoryPath, resolved);
                if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar))
                {
                    path = relative;
                }
                else
                {
                    path = store.ImportImage(resolved);
                    imported = path;
                }
            }
        }
        item.PlacedImagePath = path;
        item.PlacementTargetType = targetType.Trim();
        return imported;
    }

    public static void RemoveUnusedImage(MasterPlaceableItemsStore store, string imagePath)
    {
        try
        {
            File.Delete(store.ResolvePath(imagePath));
        }
        catch (IOException exception)
        {
            System.Diagnostics.Debug.WriteLine(exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            System.Diagnostics.Debug.WriteLine(exception.Message);
        }
    }
}
