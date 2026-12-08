using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace StreetDesignerVisual.Services;
public static class StreetToolboxPlacement
{
    public static void Prepare(StreetBlockDefinition definition, bool curved)
    {
        if (curved)
        {
            var centerline = definition.Streets[0].Centerline.Points;
            centerline.Clear();
            centerline.Add(new() { X = 0, Y = 0 });
            centerline.Add(new() { X = 75, Y = 15 });
            centerline.Add(new() { X = 225, Y = 135 });
            centerline.Add(new() { X = 300, Y = 150 });
        }
        // Toolbox pieces are level; the shared curve preset includes a demonstration hill.
        foreach (var street in definition.Streets)
        {
            foreach (var controlPoint in street.Centerline.Points)
            {
                controlPoint.Z = 0;
            }
        }
        // Anchor the visible component center to the cursor, including asymmetric presets.
        var points = StreetLayout.Information(definition).Boundaries.Values.SelectMany(p => p).ToArray();
        double centerX = (points.Min(p => p.X) + points.Max(p => p.X)) / 2;
        double centerY = (points.Min(p => p.Y) + points.Max(p => p.Y)) / 2;
        foreach (var street in definition.Streets)
        {
            foreach (var controlPoint in street.Centerline.Points)
            {
                controlPoint.X -= centerX;
                controlPoint.Y -= centerY;
            }
        }
    }
}
