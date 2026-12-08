using System.Text.Json;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldPathSerialization
{
    public static List<WorldPathDefinition> Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind == JsonValueKind.Object)
        {
            json = document.RootElement.GetProperty("Paths").GetRawText();
        }
        var paths = JsonSerializer.Deserialize<List<WorldPathDefinition>>(json) ?? throw new InvalidOperationException("Paths cannot be null.");
        Validate(paths);
        return paths;
    }
    public static string Write(IEnumerable<WorldPathDefinition> paths)
    {
        var entries = paths.ToList();
        Validate(entries);
        return JsonSerializer.Serialize(entries);
    }
    public static void Validate(IReadOnlyList<WorldPathDefinition> paths)
    {
        if (paths.Any(path => path is null || path.PathId == Guid.Empty || string.IsNullOrWhiteSpace(path.Name) || path.Points is null || path.Keyframes is null)
            || paths.Select(path => path.PathId).Distinct().Count() != paths.Count)
        {
            throw new ArgumentException("Paths require unique IDs, names, points and keyframe collections.");
        }
        foreach (var path in paths)
        {
            if (path.RouteSet is { } set && (set.Routes is null || set.Routes.Any(route=>route is null || route.PathIds is null)))
                throw new ArgumentException("Route sets require named alternatives and path lists.");
            if (path.Points.Any(point => point is null) || path.Keyframes.Any(frame => frame is null))
            {
                throw new ArgumentException("Path points and keyframes cannot be null.");
            }
        }
    }
}
