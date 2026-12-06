namespace CatoriInterfaces.Parts;
public sealed class Part3DPlacement
{
    public Guid OccurrenceId {
        get;
        set;
    } = Guid.NewGuid();
    public Guid ChildPartKey {
        get;
        set;
    }
    public string Name {
        get;
        set;
    } = "Component";
    public double X {
        get;
        set;
    }
    public double Y {
        get;
        set;
    }
    public double Z {
        get;
        set;
    }
    public double RotationX {
        get;
        set;
    }
    public double RotationY {
        get;
        set;
    }
    public double RotationZ {
        get;
        set;
    }
}
