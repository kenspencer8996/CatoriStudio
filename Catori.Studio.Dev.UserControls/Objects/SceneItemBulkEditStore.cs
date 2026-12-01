using System.IO;
using System.Text.Json;
using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneItemBulkEditStore
{
    public static void Save(MasterPlaceableItemsStore store, long sceneId, IReadOnlyList<PlaceableItemEntity> items)
    {
        var previous = new Dictionary<string, byte[]?>();
        foreach (var item in items)
        {
            string path = SceneItemPropertiesStore.GetPath(store, sceneId, item.ItemDefinitionId);
            if (!previous.TryAdd(path, File.Exists(path) ? File.ReadAllBytes(path) : null))
            {
                throw new ArgumentException("The selection contains duplicate items.");
            }
            JsonSerializer.Serialize(item);
        }
        var saved = new List<string>();
        try
        {
            foreach (var item in items)
            {
                SceneItemPropertiesStore.Save(store, sceneId, item);
                saved.Add(SceneItemPropertiesStore.GetPath(store, sceneId, item.ItemDefinitionId));
            }
        }
        catch (Exception exception)
        {
            var errors = new List<Exception> { exception };
            foreach (string path in saved)
            {
                try
                {
                    if (previous[path] is byte[] bytes)
                    {
                        File.WriteAllBytes(path, bytes);
                    }
                    else
                    {
                        File.Delete(path);
                    }
                }
                catch (Exception rollbackException)
                {
                    errors.Add(rollbackException);
                }
            }
            if (errors.Count > 1)
            {
                throw new AggregateException("Saving failed and some scene overrides could not be restored. Refresh the scene before retrying.", errors);
            }
            throw;
        }
    }
}
