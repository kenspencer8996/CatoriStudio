using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class BuildingDefinition : BuildingSettings
{
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private string name = "New building";
    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }
    private string buildingType = "";
    public string BuildingType
    {
        get => buildingType;
        set => Set(ref buildingType, value ?? "");
    }
    private string buildingSubtype = "";
    public string BuildingSubtype
    {
        get => buildingSubtype;
        set => Set(ref buildingSubtype, value ?? "");
    }
    private double width = 40;
    public double Width
    {
        get => width;
        set => Set(ref width, value);
    }
    private double depth = 30;
    public double Depth
    {
        get => depth;
        set => Set(ref depth, value);
    }
    private double height = 10;
    public double Height
    {
        get => height;
        set => Set(ref height, value);
    }
    private double wallThickness = .5;
    public double WallThickness
    {
        get => wallThickness;
        set => Set(ref wallThickness, value);
    }
    private double foundationHeight = .5;
    public double FoundationHeight
    {
        get => foundationHeight;
        set => Set(ref foundationHeight, value);
    }
    private string color = "#DDD4BF";
    public string Color
    {
        get => color;
        set => Set(ref color, value);
    }
    public string SourcePath
    {
        get;
        set;
    } = "";
    public BuildingSiteSettings Site { get; set; } = new();
    public BuildingRoofDefinition Roof
    {
        get;
        set;
    } = new();
    public BuildingWallDefinition Front
    {
        get;
        set;
    } = new() { InheritFront = false };
    public BuildingWallDefinition Rear
    {
        get;
        set;
    } = new();
    public BuildingWallDefinition Left
    {
        get;
        set;
    } = new();
    public BuildingWallDefinition Right
    {
        get;
        set;
    } = new();
    public BuildingPorchDefinition Porch
    {
        get;
        set;
    } = new();
    public ObservableCollection<BuildingDoorDefinition> Doors
    {
        get;
        set;
    } = new() { new() };
    public ObservableCollection<BuildingWindowDefinition> Windows
    {
        get;
        set;
    } = new();
}
