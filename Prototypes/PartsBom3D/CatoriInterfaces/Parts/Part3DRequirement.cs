namespace CatoriInterfaces.Parts;
public sealed class Part3DRequirement
{
    public Guid PartKey {
        get;
        set;
    }
    public decimal Quantity {
        get;
        set;
    } = 1;
    public decimal ScrapFactor {
        get;
        set;
    }
}
