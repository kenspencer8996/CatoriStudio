namespace Catori.Studio.Dev.Data.Data;
public sealed class BomPart
{
    public int PartId {
        get;
        set;
    }
    public string PartName {
        get;
        set;
    } = string.Empty;
    public string Description {
        get;
        set;
    } = string.Empty;
    public string? ImagePath {
        get;
        set;
    }
    public string UnitOfMeasure {
        get;
        set;
    } = "pcs";
    public decimal CostPerUnit {
        get;
        set;
    }
    public Guid PartKey {
        get;
        set;
    }
    public string Visual3DJson {
        get;
        set;
    } = "";
    public string Assembly3DJson {
        get;
        set;
    } = "";
    public bool IsMeasured {
        get;
        set;
    }
    public decimal RequiredDiscreteQuantity {
        get;
        set;
    }
    public bool Has3DVisual => !string.IsNullOrWhiteSpace(Visual3DJson);
    public int ChildCount {
        get;
        set;
    }
    public string DisplayName => $"{PartName} ({ChildCount})";
    public override string ToString() => DisplayName;
}
