namespace Catori.Studio.Dev.Data.Entities;

public class PlaceableItemCollection
{
    public bool UseShelfLineLayout { get; set; }
    public int SceneId { get; set; }
    public long DestinationId { get; set; }
    public string DestinationType { get; set; } = "Shelf";
    public ModeType Mode { get; set; } = ModeType.Fixed;
    public int MinimumCount { get; set; } = 1;
    public int MaximumCount { get; set; } = 5;
    public int Seed { get; set; } = 1;
    public bool AllowDuplicates { get; set; } = true;
    public List<PlaceableItemEntity> Items { get; set; } = new();
    public List<long> GeneratedSceneItemIds { get; set; } = new();
}

