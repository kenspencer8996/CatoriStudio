namespace Catori.Studio.Dev.Data.Entities;

/// <summary>Studio-wide definitions, independent of scene destinations and stock.</summary>
public class MasterPlaceableItemsCollection
{
    public int SchemaVersion { get; set; } = 1;
    public int NextItemDefinitionId { get; set; } = 1;
    public List<PlaceableItemEntity> Items { get; set; } = new();
}
