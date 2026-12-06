using System.Windows.Media;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed class MasterPlacementCatalogEntry
{
    public PlaceableItemEntity Item { get; }
    public ImageSource? Thumbnail { get; }
    public string ImageStatus { get; }

    public MasterPlacementCatalogEntry(PlaceableItemEntity item, ImageSource? thumbnail, string imageStatus)
    {
        Item = item;
        Thumbnail = thumbnail;
        ImageStatus = imageStatus;
    }
}
