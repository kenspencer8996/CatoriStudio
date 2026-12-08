using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class StreetAccessoryLocation : StreetSettings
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
    private double rotationZ = 0;
    public double RotationZ
    {
        get => rotationZ;
        set => Set(ref rotationZ, value);
    }
    private string suggestedUse = "Tree / light / sign / bench / hydrant / bin / landscaping";
    public string SuggestedUse
    {
        get => suggestedUse;
        set => Set(ref suggestedUse, value);
    }

}
