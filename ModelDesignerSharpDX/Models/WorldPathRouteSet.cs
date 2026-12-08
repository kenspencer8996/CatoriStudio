namespace ModelDesignerSharpDX.Models;
public sealed class WorldPathRouteSet
{
    public string Mode { get; set; } = "Alternate";
    public List<WorldPathRoute> Routes { get; set; } = new();
}
public sealed class WorldPathRoute
{
    public string Name { get; set; } = "Route";
    public List<Guid> PathIds { get; set; } = new();
}
