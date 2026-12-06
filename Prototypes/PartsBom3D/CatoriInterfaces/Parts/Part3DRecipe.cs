namespace CatoriInterfaces.Parts;
public sealed class Part3DRecipe
{
    public Guid PartKey {
        get;
        set;
    } = Guid.NewGuid();
    public int CatalogPartId {
        get;
        set;
    }
    public string Name {
        get;
        set;
    } = "Part";
    public string Unit {
        get;
        set;
    } = "pcs";
    public bool IsMeasured {
        get;
        set;
    }
    public decimal CostPerUnit {
        get;
        set;
    }
    public Part3DVisual? Visual {
        get;
        set;
    }
    public List<Part3DRequirement> Requirements {
        get;
        set;
    } = new();
    public List<Part3DPlacement> Placements {
        get;
        set;
    } = new();
}
