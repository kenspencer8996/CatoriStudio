using System.Collections.ObjectModel;
namespace ModelDesignerSharpDX.Models;
public sealed class StreetConnection : StreetSettings
{
    private Guid id = Guid.NewGuid();
    public Guid Id
    {
        get => id;
        set => Set(ref id, value);
    }
    private Guid fromStreetId = Guid.Empty;
    public Guid FromStreetId
    {
        get => fromStreetId;
        set => Set(ref fromStreetId, value);
    }
    private Guid toStreetId = Guid.Empty;
    public Guid ToStreetId
    {
        get => toStreetId;
        set => Set(ref toStreetId, value);
    }
    private bool fromEnd = true;
    public bool FromEnd
    {
        get => fromEnd;
        set => Set(ref fromEnd, value);
    }
    private bool toEnd = false;
    public bool ToEnd
    {
        get => toEnd;
        set => Set(ref toEnd, value);
    }
    private string kind = "Intersection";
    public string Kind
    {
        get => kind;
        set => Set(ref kind, value);
    }

    // For Driveway, Parking lot, Building entrance and Sidewalk links, this is an editable standard Studio path in block coordinates.
    public WorldPathDefinition Link
    {
        get;
        set;
    } = new() { Name = "Connection" };

}
