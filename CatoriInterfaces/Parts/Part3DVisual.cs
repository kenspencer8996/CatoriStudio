namespace CatoriInterfaces.Parts;
public sealed class Part3DVisual
{
    public string ModelPath {
        get;
        set;
    } = "";
    public bool SourceYUp {
        get;
        set;
    } = true;
    public double LengthFeet {
        get;
        set;
    } = 1;
    public double WidthFeet {
        get;
        set;
    } = 1;
    public double HeightFeet {
        get;
        set;
    } = 1;
}
