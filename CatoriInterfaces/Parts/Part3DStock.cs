namespace CatoriInterfaces.Parts;
public sealed class Part3DStock
{
    public Guid ControlInstanceId {
        get;
        set;
    }
    public Guid PartKey {
        get;
        set;
    }
    public decimal Quantity {
        get;
        set;
    }
}
