using System.Text.Json;

namespace Catori.Studio.Dev.Data.Entities;

public sealed class SceneContainerEntity
{
    public long SceneContainerId { get; set; }
    public long SceneId { get; set; }
    public string Name { get; set; } = "ShelfUnit1";
    public string Description { get; set; } = "";
    public string LocationJSON { get; set; } = "{}";
    public SceneContainerLocation Location => JsonSerializer.Deserialize<SceneContainerLocation>(LocationJSON) ?? new();
    public double X => Location.X;
    public double Y => Location.Y;
    public double Width => Location.Width;
    public double Height => Location.Height;
    public double RotationDegrees => Location.RotationDegrees;
}


