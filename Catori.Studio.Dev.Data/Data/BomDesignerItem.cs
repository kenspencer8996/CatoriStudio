namespace Catori.Studio.Dev.Data.Data;
public sealed class BomDesignerItem
{
    public int BomId {
        get;
        set;
    }
    public int ParentPartId {
        get;
        set;
    }
    public int ChildPartId {
        get;
        set;
    }
    public string PartName {
        get;
        set;
    } = string.Empty;
    public decimal Quantity {
        get;
        set;
    }
    public double X {
        get;
        set;
    }
    public double Y {
        get;
        set;
    }
}
