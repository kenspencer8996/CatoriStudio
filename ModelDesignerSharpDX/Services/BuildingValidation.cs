using System.IO;
using System.Windows.Media;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class BuildingValidation
{
    public static IReadOnlyList<BuildingOpening> Openings(BuildingDefinition definition, BuildingWallSide wall = BuildingWallSide.Front)
    {
        return definition.Doors.Where(door=>door.Wall==wall).Select(door => new BuildingOpening(BuildingWallCoordinates.AlongSign(wall)*door.Position - door.Width / 2, definition.FoundationHeight, door.Width, door.Height))
            .Concat((wall==BuildingWallSide.Front?definition.Windows:Enumerable.Empty<BuildingWindowDefinition>()).Select(window => new BuildingOpening(window.Position - window.Width / 2, window.HeightAboveGround, window.Width, window.Height))).ToList();
    }
    private static void Require([System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool condition, string message)
    {
        if (!condition)
        {
            throw new ArgumentException(message);
        }
    }
    public static void Positive(double value, string name, bool allowZero = false)
    {
        Require(double.IsFinite(value) && (allowZero ? value >= 0 : value > 0) && value <= 100000, name + " must be " + (allowZero ? "zero or positive" : "positive") + " and finite (maximum 100,000 feet).");
    }
    public static void Color(string value, string name)
    {
        Require(!string.IsNullOrWhiteSpace(value), name + ": enter a color name or #RRGGBB.");
        try
        {
            _ = (System.Windows.Media.Color)ColorConverter.ConvertFromString(value);
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException or ArgumentException)
        {
            throw new ArgumentException(name + ": enter a color name or #RRGGBB.");
        }
    }
    public static void Validate(BuildingDefinition d)
    {
        Require(d.Roof is not null && d.Porch is not null && d.Front is not null && d.Rear is not null && d.Left is not null && d.Right is not null && d.Doors is not null && d.Windows is not null, "Building components are missing.");
        Require(d.Id != Guid.Empty && !string.IsNullOrWhiteSpace(d.Name), "Enter a building name and valid ID.");
        BuildingSiteLayout.Validate(d);
        Positive(d.Width, "Width");
        Positive(d.Depth, "Depth");
        Positive(d.Height, "Height");
        Positive(d.WallThickness, "Wall thickness");
        Positive(d.FoundationHeight, "Foundation height", true);
        Require(d.WallThickness * 2 < Math.Min(d.Width, d.Depth), "Wall thickness must leave interior space.");
        Color(d.Color, "Building color");
        var ids = new List<Guid> { d.Id, d.Roof.Id, d.Porch.Id };
        foreach (var wall in new[] { d.Front, d.Rear, d.Left, d.Right })
        {
            ids.Add(wall.Id);
            Require(Enum.IsDefined(wall.Appearance), "Select a valid wall appearance.");
            if (!string.IsNullOrWhiteSpace(wall.Color))
            {
                Color(wall.Color, "Wall color");
            }
            if (!string.IsNullOrWhiteSpace(wall.TexturePath))
            {
                Require(!string.IsNullOrWhiteSpace(wall.TextureData) || File.Exists(wall.TexturePath), "Wall texture file does not exist.");
            }
        }
        Require(d.Doors.All(door => door is not null) && d.Windows.All(window => window is not null), "Door/window definitions cannot be null.");
        Require(d.Doors.Count + d.Windows.Count <= 200, "A building supports up to 200 openings.");
        foreach (var door in d.Doors)
        {
            ids.Add(door.Id);
            Require(Enum.IsDefined(door.Wall), "Choose a valid wall for each door.");
            Require(Enum.IsDefined(door.Type), "Select a valid door type.");
            Color(door.Color, "Door color");
            Color(door.FrameColor, "Door frame color");
        }
        foreach (var window in d.Windows)
        {
            ids.Add(window.Id);
            Require(Enum.IsDefined(window.Type), "Select a valid window type.");
            Color(window.FrameColor, "Window frame color");
            Color(window.GlassColor, "Window glass color");
            Require(double.IsFinite(window.GlassOpacity) && window.GlassOpacity >= 0 && window.GlassOpacity <= 1, "Glass opacity must be between 0 and 1.");
        }
        Require(ids.All(id => id != Guid.Empty) && ids.Distinct().Count() == ids.Count, "Building and component IDs must be unique.");
        foreach(var wall in Enum.GetValues<BuildingWallSide>())
        {
        double span = BuildingWallCoordinates.Span(d,wall);
        var openings = Openings(d,wall);
        for (int i = 0; i < openings.Count; i++)
        {
            var a = openings[i];
            Positive(a.Width, "Opening width");
            Positive(a.Height, "Opening height");
            Require(double.IsFinite(a.Left + a.Bottom) && a.Left >= -span / 2 + d.WallThickness && a.Right <= span / 2 - d.WallThickness && a.Bottom >= d.FoundationHeight && a.Top <= d.FoundationHeight + d.Height, "Door/window " + (i + 1) + " extends beyond the selected wall.");
            for (int j = 0; j < i; j++)
            {
                var b = openings[j];
                Require(!(a.Left < b.Right + .05 && a.Right > b.Left - .05 && a.Bottom < b.Top + .05 && a.Top > b.Bottom - .05), "Door/window openings overlap. Leave at least 0.05 feet between openings.");
            }
        }
        }
        Require(Enum.IsDefined(d.Roof.Type) && Enum.IsDefined(d.Roof.PeakDirection), "Select a valid roof type and peak direction.");
        Positive(d.Roof.Thickness, "Roof thickness");
        Positive(d.Roof.Overhang, "Roof overhang", true);
        Require(d.Roof.Thickness < d.Height && d.Roof.Overhang <= Math.Max(d.Width, d.Depth), "Roof thickness or overhang is too large.");
        if (d.Roof.Type == BuildingRoofType.Gable)
        {
            Positive(d.Roof.PeakHeight, "Peak height");
        }
        Color(d.Roof.Color, "Roof color");
        Require(Enum.IsDefined(d.Porch.Type), "Select a valid porch type.");
        if (d.Porch.Type != BuildingPorchType.None)
        {
            var p = d.Porch;
            Positive(p.Width, "Porch width");
            Positive(p.Depth, "Porch depth");
            Positive(p.FloorHeight, "Porch floor height", true);
            Positive(p.FloorThickness, "Porch floor thickness");
            Require(p.Width <= d.Width && p.FloorThickness <= p.FloorHeight, "Porch width exceeds the building, or floor thickness extends below ground.");
            Color(p.FloorColor, "Porch floor color");
            if (p.Type >= BuildingPorchType.Covered)
            {
                Positive(p.RoofHeight, "Porch roof height");
                Positive(p.RoofThickness, "Porch roof thickness");
                Require(p.RoofHeight > p.FloorHeight && p.RoofHeight + p.RoofThickness <= d.FoundationHeight + d.Height, "Porch roof must be above the floor and below the building eaves.");
                Color(p.RoofColor, "Porch roof color");
            }
            if (p.Type >= BuildingPorchType.Columns)
            {
                Require(p.ColumnCount >= 2 && p.ColumnCount <= 32, "Use between 2 and 32 porch columns.");
                Positive(p.ColumnWidth, "Column width");
                Positive(p.ColumnDepth, "Column depth");
                Require(p.ColumnWidth * p.ColumnCount < p.Width && p.ColumnDepth < p.Depth, "Columns must fit the porch.");
                Color(p.ColumnColor, "Column color");
            }
            if (p.Type == BuildingPorchType.Railings)
            {
                Positive(p.RailingHeight, "Railing height");
                Require(p.RailingHeight < p.RoofHeight - p.FloorHeight, "Railings must fit below the porch roof.");
            }
        }
    }
}
