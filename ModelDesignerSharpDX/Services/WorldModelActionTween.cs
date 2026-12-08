namespace ModelDesignerSharpDX.Services;
internal sealed class WorldModelActionTween
{
    public double Start
    {
        get;
        init;
    }
    public double End
    {
        get;
        init;
    }
    public double Duration
    {
        get;
        init;
    }
    public double Elapsed
    {
        get;
        set;
    }
    public required Action<double> Apply
    {
        get;
        init;
    }
}
