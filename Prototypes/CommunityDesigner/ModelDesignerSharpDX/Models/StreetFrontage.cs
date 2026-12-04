using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class StreetFrontage : StreetSettings
{
    private Guid streetId = Guid.Empty;
    public Guid StreetId
    {
        get => streetId;
        set => Set(ref streetId, value);
    }
    private string side = "Left";
    public string Side
    {
        get => side;
        set => Set(ref side, value);
    }
    private double x = 0;
    public double X
    {
        get => x;
        set => Set(ref x, value);
    }
    private double y = 0;
    public double Y
    {
        get => y;
        set => Set(ref y, value);
    }
    private double z = 0;
    public double Z
    {
        get => z;
        set => Set(ref z, value);
    }
    private double facingDegrees = 0;
    public double FacingDegrees
    {
        get => facingDegrees;
        set => Set(ref facingDegrees, value);
    }
    private double availableFrontage = 0;
    public double AvailableFrontage
    {
        get => availableFrontage;
        set => Set(ref availableFrontage, value);
    }
    private double lotDepth = 0;
    public double LotDepth
    {
        get => lotDepth;
        set => Set(ref lotDepth, value);
    }
    private double drivewayX = 0;
    public double DrivewayX
    {
        get => drivewayX;
        set => Set(ref drivewayX, value);
    }
    private double drivewayY = 0;
    public double DrivewayY
    {
        get => drivewayY;
        set => Set(ref drivewayY, value);
    }
    private double pedestrianX = 0;
    public double PedestrianX
    {
        get => pedestrianX;
        set => Set(ref pedestrianX, value);
    }
    private double pedestrianY = 0;
    public double PedestrianY
    {
        get => pedestrianY;
        set => Set(ref pedestrianY, value);
    }

    public double DrivewayZ
    {
        get;
        set;
    }
    public double PedestrianZ
    {
        get;
        set;
    }
}
