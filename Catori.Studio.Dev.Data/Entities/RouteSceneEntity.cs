namespace Catori.Studio.Dev.Data.Entities;

public sealed class RouteSceneEntity
{
    public long RouteSceneId { get; set; }
    public long RouteId { get; set; }
    public long LayoutSceneId { get; set; }
    public long Sequence { get; set; }
}
