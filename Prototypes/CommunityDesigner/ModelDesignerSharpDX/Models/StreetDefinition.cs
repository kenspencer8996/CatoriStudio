using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class StreetDefinition : StreetSettings
{
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private string name = "Residential street";
    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }
    private string streetType = "Residential";
    public string StreetType
    {
        get => streetType;
        set => Set(ref streetType, value);
    }
    private double width = 24;
    public double Width
    {
        get => width;
        set => Set(ref width, value);
    }
    private int lanes = 2;
    public int Lanes
    {
        get => lanes;
        set => Set(ref lanes, value);
    }
    private double laneWidth = 12;
    public double LaneWidth
    {
        get => laneWidth;
        set => Set(ref laneWidth, value);
    }
    private string trafficDirection = "Two-way";
    public string TrafficDirection
    {
        get => trafficDirection;
        set => Set(ref trafficDirection, value);
    }
    private string surfaceMaterial = "Asphalt";
    public string SurfaceMaterial
    {
        get => surfaceMaterial;
        set => Set(ref surfaceMaterial, value);
    }
    private string surfaceColor = "#45484B";
    public string SurfaceColor
    {
        get => surfaceColor;
        set => Set(ref surfaceColor, value);
    }
    private string centerlineStyle = "Double";
    public string CenterlineStyle
    {
        get => centerlineStyle;
        set => Set(ref centerlineStyle, value);
    }
    private string centerlineColor = "Yellow";
    public string CenterlineColor
    {
        get => centerlineColor;
        set => Set(ref centerlineColor, value);
    }
    private string dividerColor = "White";
    public string DividerColor
    {
        get => dividerColor;
        set => Set(ref dividerColor, value);
    }
    private double lineWidth = .4;
    public double LineWidth
    {
        get => lineWidth;
        set => Set(ref lineWidth, value);
    }
    private double dashLength = 10;
    public double DashLength
    {
        get => dashLength;
        set => Set(ref dashLength, value);
    }
    private double dashSpacing = 20;
    public double DashSpacing
    {
        get => dashSpacing;
        set => Set(ref dashSpacing, value);
    }
    private bool laneDividers = true;
    public bool LaneDividers
    {
        get => laneDividers;
        set => Set(ref laneDividers, value);
    }
    private bool edgeLines = true;
    public bool EdgeLines
    {
        get => edgeLines;
        set => Set(ref edgeLines, value);
    }
    private bool stopLines = false;
    public bool StopLines
    {
        get => stopLines;
        set => Set(ref stopLines, value);
    }
    private bool crosswalks = false;
    public bool Crosswalks
    {
        get => crosswalks;
        set => Set(ref crosswalks, value);
    }
    private bool arrows = false;
    public bool Arrows
    {
        get => arrows;
        set => Set(ref arrows, value);
    }
    private bool parkingMarkings = false;
    public bool ParkingMarkings
    {
        get => parkingMarkings;
        set => Set(ref parkingMarkings, value);
    }
    private double shoulderWidth = 2;
    public double ShoulderWidth
    {
        get => shoulderWidth;
        set => Set(ref shoulderWidth, value);
    }
    private string sidewalkSides = "Both";
    public string SidewalkSides
    {
        get => sidewalkSides;
        set => Set(ref sidewalkSides, value);
    }
    private double sidewalkWidth = 5;
    public double SidewalkWidth
    {
        get => sidewalkWidth;
        set => Set(ref sidewalkWidth, value);
    }
    private string sidewalkMaterial = "Concrete";
    public string SidewalkMaterial
    {
        get => sidewalkMaterial;
        set => Set(ref sidewalkMaterial, value);
    }
    private string sidewalkColor = "#BFC1BE";
    public string SidewalkColor
    {
        get => sidewalkColor;
        set => Set(ref sidewalkColor, value);
    }
    private double sidewalkElevation = .5;
    public double SidewalkElevation
    {
        get => sidewalkElevation;
        set => Set(ref sidewalkElevation, value);
    }
    private double sidewalkDistance = 0;
    public double SidewalkDistance
    {
        get => sidewalkDistance;
        set => Set(ref sidewalkDistance, value);
    }
    private bool curbs = true;
    public bool Curbs
    {
        get => curbs;
        set => Set(ref curbs, value);
    }
    private double curbHeight = .5;
    public double CurbHeight
    {
        get => curbHeight;
        set => Set(ref curbHeight, value);
    }
    private double greenSpaceWidth = 4;
    public double GreenSpaceWidth
    {
        get => greenSpaceWidth;
        set => Set(ref greenSpaceWidth, value);
    }
    private double elevation = 0;
    [System.Text.Json.Serialization.JsonIgnore]
    public double Elevation
    {
        get => elevation;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentException("Street elevation must be finite.");
            }
            double delta = value - elevation;
            if (delta == 0)
            {
                return;
            }
            foreach (var point in Centerline.Points)
            {
                point.Z += delta;
            }
            Set(ref elevation, value);
        }
    }
    // JSON assigns the datum without translating already-absolute centerline coordinates a second time.
    [System.Text.Json.Serialization.JsonPropertyName("Elevation")]
    public double StoredElevation
    {
        get => elevation;
        set => Set(ref elevation, value, nameof(Elevation));
    }
    private bool curved = false;
    public bool Curved
    {
        get => curved;
        set => Set(ref curved, value);
    }
    private bool culDeSac = false;
    public bool CulDeSac
    {
        get => culDeSac;
        set => Set(ref culDeSac, value);
    }
    private double bulbRadius = 35;
    public double BulbRadius
    {
        get => bulbRadius;
        set => Set(ref bulbRadius, value);
    }
    private double lotDepth = 100;
    public double LotDepth
    {
        get => lotDepth;
        set => Set(ref lotDepth, value);
    }
    private double frontageSpacing = 50;
    public double FrontageSpacing
    {
        get => frontageSpacing;
        set => Set(ref frontageSpacing, value);
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public double Length => Services.WorldPathMetrics.Length(Services.StreetLayout.Sample(this));
    public WorldPathDefinition Centerline
    {
        get;
        set;
    } = new() { Name = "Street centerline", Color = "OrangeRed", Points = new() { new() { X = 0 }, new() { X = 300 } } };

}
