namespace CatoriInterfaces.Parts;
public sealed class Part3DAssignment
{
    public Guid ControlInstanceId {
        get;
        set;
    }
    public Guid OutputPartKey {
        get;
        set;
    }
    public Guid SequenceId {
        get;
        set;
    }
    public decimal Capacity {
        get;
        set;
    } = 10;
    public double OutputX {
        get;
        set;
    }
    public double OutputY {
        get;
        set;
    }
    public double OutputZ {
        get;
        set;
    }
    public bool ProcessOnSequenceCompleted {
        get;
        set;
    }
}
