namespace ModelDesignerSharpDX.Models;

public static class SceneComponentPresets
{
    public static SceneComponentDefinition Create(SceneComponentKind kind)
    {
        return kind switch
        {
            SceneComponentKind.AirportKiosk => new() { Kind = kind, Name = "Airport kiosk", Variant = "CheckIn", Width = 0.7, Depth = 0.65, Height = 1.65 },
            SceneComponentKind.SimpleCar => new() { Kind = kind, Name = "Simple car", Variant = "Blue", Width = 1.8, Depth = 4.2, Height = 1.5 },
            SceneComponentKind.Counter => new() { Kind = kind, Name = "Counter", Variant = "Kitchen", Width = 2.4, Depth = 0.8, Height = 0.95 },
            SceneComponentKind.Shelf => new() { Kind = kind, Name = "Shelf", Variant = "Wood", Width = 1.8, Depth = 0.65, Height = 2, Levels = 4 },
            SceneComponentKind.Item => new() { Kind = kind, Name = "Item", Variant = "Orange", Width = 0.25, Depth = 0.25, Height = 0.25 },
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    public static IReadOnlyList<string> Variants(SceneComponentKind kind)
    {
        return kind switch
        {
            SceneComponentKind.AirportKiosk => new[] { "CheckIn", "Information", "Pedestal", "Cabinet", "AngledTerminal" },
            SceneComponentKind.SimpleCar => new[] { "Blue", "Red", "White" },
            SceneComponentKind.Counter => new[] { "Kitchen", "Airport", "Service" },
            SceneComponentKind.Shelf => new[] { "Wood", "Industrial" },
            _ => new[] { "Orange", "Blue", "White" }
        };
    }
}
