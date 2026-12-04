using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class BuildingPorchDefinition : BuildingSettings
{
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private BuildingPorchType type = BuildingPorchType.None;
    public BuildingPorchType Type
    {
        get => type;
        set => Set(ref type, value);
    }
    private double width = 16;
    public double Width
    {
        get => width;
        set => Set(ref width, value);
    }
    private double depth = 6;
    public double Depth
    {
        get => depth;
        set => Set(ref depth, value);
    }
    private double floorHeight = .5;
    public double FloorHeight
    {
        get => floorHeight;
        set => Set(ref floorHeight, value);
    }
    private double floorThickness = .3;
    public double FloorThickness
    {
        get => floorThickness;
        set => Set(ref floorThickness, value);
    }
    private double roofHeight = 9;
    public double RoofHeight
    {
        get => roofHeight;
        set => Set(ref roofHeight, value);
    }
    private double roofThickness = .3;
    public double RoofThickness
    {
        get => roofThickness;
        set => Set(ref roofThickness, value);
    }
    private int columnCount = 4;
    public int ColumnCount
    {
        get => columnCount;
        set => Set(ref columnCount, value);
    }
    private double columnWidth = .4;
    public double ColumnWidth
    {
        get => columnWidth;
        set => Set(ref columnWidth, value);
    }
    private double columnDepth = .4;
    public double ColumnDepth
    {
        get => columnDepth;
        set => Set(ref columnDepth, value);
    }
    private double railingHeight = 3;
    public double RailingHeight
    {
        get => railingHeight;
        set => Set(ref railingHeight, value);
    }
    private bool steps = true;
    public bool Steps
    {
        get => steps;
        set => Set(ref steps, value);
    }
    private string floorColor = "#A69B88";
    public string FloorColor
    {
        get => floorColor;
        set => Set(ref floorColor, value);
    }
    private string roofColor = "#48586A";
    public string RoofColor
    {
        get => roofColor;
        set => Set(ref roofColor, value);
    }
    private string columnColor = "#EEEEEE";
    public string ColumnColor
    {
        get => columnColor;
        set => Set(ref columnColor, value);
    }
}
