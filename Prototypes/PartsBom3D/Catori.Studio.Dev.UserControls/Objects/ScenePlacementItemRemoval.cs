using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class ScenePlacementItemRemoval
{
    public static void RemoveCopy(PlaceableItemCollection collection, IReadOnlyList<StoreContentPlacement> plan, int index)
    {
        if (index < 0 || index >= plan.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
        collection.Items = plan.Where((_, placementIndex) => placementIndex != index).Select(placement =>
        {
            var item = Catori.Studio.Dev.Data.Data.MasterPlaceableItemsStore.CopyItem(placement.Item);
            item.Quantity = 1;
            return item;
        }).ToList();
        for (int order = 0; order < collection.Items.Count; order++)
        {
            collection.Items[order].PlacementOrder = order;
        }
        collection.Mode = collection.Items.Count == 0 ? ModeType.Empty : ModeType.Fixed;
    }

    public static bool Contains(StoreContentPlacement placement, System.Windows.Point point)
    {
        var bounds = placement.Bounds;
        var rotation = new System.Windows.Media.RotateTransform(placement.RotationDegrees,
            bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        return bounds.Contains(rotation.Inverse.Transform(point));
    }

    public static bool Remove(PlaceableItemCollection collection, int itemDefinitionId)
    {
        if (collection.Items.RemoveAll(item => item.ItemDefinitionId == itemDefinitionId) == 0)
        {
            return false;
        }
        if (collection.Items.Count == 0)
        {
            collection.Mode = ModeType.Empty;
        }
        else if (collection.Mode == ModeType.Random && !collection.AllowDuplicates)
        {
            int available = collection.Items.GroupBy(item => (item.ItemDefinitionId, item.ImagePath)).Count();
            collection.MinimumCount = Math.Min(collection.MinimumCount, available);
            collection.MaximumCount = Math.Min(collection.MaximumCount, available);
        }
        return true;
    }
}

