namespace CommunityDesigner.Models;
public sealed class CommunityConnection
{
    public Guid Id
    {
        get;
        set;
    } = Guid.NewGuid();
    public Guid FromInstanceId
    {
        get;
        set;
    }
    public Guid FromStreetId
    {
        get;
        set;
    }
    public bool FromEnd
    {
        get;
        set;
    }
    public Guid ToInstanceId
    {
        get;
        set;
    }
    public Guid ToStreetId
    {
        get;
        set;
    }
    public bool ToEnd
    {
        get;
        set;
    }
}
