namespace Catori.Studio.Dev.Data.Entities;

public sealed class RouteEntity
{
    public long RouteId { get; set; }
    public long ViewId { get; set; }
    public string RouteName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public long IsEnabled { get; set; }
}
