using System.IO;
using Catori.Studio.Dev.Data.Data;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneItemImageEditing
{
    public static string CreateWorkingCopy(MasterPlaceableItemsStore store, string source)
    {
        string folder = Path.Combine(store.DirectoryPath, "SceneItemImages");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, Guid.NewGuid().ToString("N") + Path.GetExtension(source));
        File.Copy(store.ResolvePath(source), path);
        return path;
    }
}
