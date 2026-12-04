using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class BuildingWindowDefinition : BuildingSettings
{
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private double position = -10;
    public double Position
    {
        get => position;
        set => Set(ref position, value);
    }
    private double heightAboveGround = 4;
    public double HeightAboveGround
    {
        get => heightAboveGround;
        set => Set(ref heightAboveGround, value);
    }
    private double width = 4;
    public double Width
    {
        get => width;
        set => Set(ref width, value);
    }
    private double height = 3;
    public double Height
    {
        get => height;
        set => Set(ref height, value);
    }
    private BuildingWindowType type = BuildingWindowType.Single;
    public BuildingWindowType Type
    {
        get => type;
        set => Set(ref type, value);
    }
    private string frameColor = "#EEEEEE";
    public string FrameColor
    {
        get => frameColor;
        set => Set(ref frameColor, value);
    }
    private string glassColor = "#9CCDDD";
    public string GlassColor
    {
        get => glassColor;
        set => Set(ref glassColor, value);
    }
    private double glassOpacity = .35;
    public double GlassOpacity
    {
        get => glassOpacity;
        set => Set(ref glassOpacity, value);
    }
}
