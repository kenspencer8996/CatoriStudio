namespace Catori.Studio.Dev.Data.Data;
public sealed class BomProduct
{
    public int ProductId {
        get;
        set;
    }
    public int PartId {
        get;
        set;
    }
    public string ProductName {
        get;
        set;
    } = string.Empty;
    public string ProductCode {
        get;
        set;
    } = string.Empty;
    public string ProductType {
        get;
        set;
    } = "Finished";
    public string PartName {
        get;
        set;
    } = string.Empty;
    public override string ToString() => $"{ProductName} ({ProductCode})";
}
