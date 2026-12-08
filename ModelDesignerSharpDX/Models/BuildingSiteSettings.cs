namespace ModelDesignerSharpDX.Models;
public sealed class BuildingSiteSettings : BuildingSettings
{
    public WorldPathPoint? RoadConnectionLocal { get; set; }
    public double BoundLotWidth { get; set; }
    public double BoundLotDepth { get; set; }
    private bool enabled = false;
    public bool Enabled { get => enabled; set => Set(ref enabled, value); }
    private bool autoSize = true;
    public bool AutoSize { get => autoSize; set => Set(ref autoSize, value); }
    private bool greenArea = true;
    public bool GreenArea { get => greenArea; set => Set(ref greenArea, value); }
    private bool driveway = true;
    public bool Driveway { get => driveway; set => Set(ref driveway, value); }
    private bool parking = true;
    public bool Parking { get => parking; set => Set(ref parking, value); }
    private bool loading = false;
    public bool Loading { get => loading; set => Set(ref loading, value); }
    private double lotWidth = 80;
    public double LotWidth { get => lotWidth; set => Set(ref lotWidth, value); }
    private double lotDepth = 100;
    public double LotDepth { get => lotDepth; set => Set(ref lotDepth, value); }
    private double parkingWidth = 54;
    public double ParkingWidth { get => parkingWidth; set => Set(ref parkingWidth, value); }
    private double parkingDepth = 42;
    public double ParkingDepth { get => parkingDepth; set => Set(ref parkingDepth, value); }
    private double spaceWidth = 9;
    public double SpaceWidth { get => spaceWidth; set => Set(ref spaceWidth, value); }
    private double spaceDepth = 18;
    public double SpaceDepth { get => spaceDepth; set => Set(ref spaceDepth, value); }
    private double laneWidth = 24;
    public double LaneWidth { get => laneWidth; set => Set(ref laneWidth, value); }
    private double drivewayWidth = 12;
    public double DrivewayWidth { get => drivewayWidth; set => Set(ref drivewayWidth, value); }
    private double loadingWidth = 12;
    public double LoadingWidth { get => loadingWidth; set => Set(ref loadingWidth, value); }
    private double loadingDepth = 35;
    public double LoadingDepth { get => loadingDepth; set => Set(ref loadingDepth, value); }
    private int requestedSpaces = 6;
    public int RequestedSpaces { get => requestedSpaces; set => Set(ref requestedSpaces, value); }
}
