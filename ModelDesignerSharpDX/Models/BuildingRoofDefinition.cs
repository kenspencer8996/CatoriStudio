using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class BuildingRoofDefinition : BuildingSettings
{
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private BuildingRoofType type = BuildingRoofType.Gable;
    public BuildingRoofType Type
    {
        get => type;
        set => Set(ref type, value);
    }
    private string color = "#48586A";
    public string Color
    {
        get => color;
        set => Set(ref color, value);
    }
    private double thickness = .3;
    public double Thickness
    {
        get => thickness;
        set => Set(ref thickness, value);
    }
    private double overhang = 1;
    public double Overhang
    {
        get => overhang;
        set => Set(ref overhang, value);
    }
    private double peakHeight = 6;
    public double PeakHeight
    {
        get => peakHeight;
        set => Set(ref peakHeight, value);
    }
    private BuildingPeakDirection peakDirection = BuildingPeakDirection.Y;
    public BuildingPeakDirection PeakDirection
    {
        get => peakDirection;
        set => Set(ref peakDirection, value);
    }
}
