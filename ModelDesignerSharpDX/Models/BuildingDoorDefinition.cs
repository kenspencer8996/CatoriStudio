using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class BuildingDoorDefinition : BuildingSettings
{
    private BuildingWallSide wall;
    public BuildingWallSide Wall { get => wall; set => Set(ref wall,value); }
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private double position = 0;
    public double Position
    {
        get => position;
        set => Set(ref position, value);
    }
    private double width = 3;
    public double Width
    {
        get => width;
        set => Set(ref width, value);
    }
    private double height = 7;
    public double Height
    {
        get => height;
        set => Set(ref height, value);
    }
    private BuildingDoorType type = BuildingDoorType.Single;
    public BuildingDoorType Type
    {
        get => type;
        set => Set(ref type, value);
    }
    private string color = "#795548";
    public string Color
    {
        get => color;
        set => Set(ref color, value);
    }
    private string frameColor = "#E9E9E9";
    public string FrameColor
    {
        get => frameColor;
        set => Set(ref frameColor, value);
    }
}
