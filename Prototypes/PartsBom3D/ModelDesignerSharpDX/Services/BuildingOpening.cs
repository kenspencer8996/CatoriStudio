namespace ModelDesignerSharpDX.Services;
public readonly record struct BuildingOpening(double Left, double Bottom, double Width, double Height)
{
    public double Right => Left + Width;
    public double Top => Bottom + Height;
}
