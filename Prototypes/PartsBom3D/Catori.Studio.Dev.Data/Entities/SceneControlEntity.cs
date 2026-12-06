using CatoriUCLibrary.Objects;

namespace Catori.Studio.Dev.Data.Entities;

public sealed class SceneControlEntity
{
    public long SceneControlId { get; set; }
    public long? SceneId { get; set; }
    public string ControlType { get; set; } = string.Empty;
    public string ControlName { get; set; } = string.Empty;
    public string ItemType { get; set; } = "Image";
    public string? MajorItemType { get; set; }
    public double Left { get; set; }
    public double Top { get; set; }
    public double Z { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public double RotationDegrees { get; set; }
    public long ZIndex { get; set; }
    public bool IsLocked { get; set; }
    public bool? IsVisible { get; set; }
    public ControlProperties ControlProperties { get; set; } = new();
    public string? MetadataJson
    {
        get => SceneControlPropertiesSerializer.Serialize(ControlProperties);
        set => ControlProperties = SceneControlPropertiesSerializer.Deserialize(value);
    }
    public string? ItemDataJson { get; set; }
    public string? Notes { get; set; }
    public string? Color { get; set; }
    public string? CreatedAt { get; set; }
    public string? UpdatedAt { get; set; }
}
