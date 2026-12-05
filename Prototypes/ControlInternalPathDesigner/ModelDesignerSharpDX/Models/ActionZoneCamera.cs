namespace ModelDesignerSharpDX.Models;

public sealed class ActionZoneCamera
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double LookX { get; set; }
    public double LookY { get; set; } = 1;
    public double LookZ { get; set; }
    public double UpX { get; set; }
    public double UpY { get; set; }
    public double UpZ { get; set; } = 1;
    public bool Orthographic { get; set; }
    public double Width { get; set; } = 20;
    public double FieldOfView { get; set; } = 65;
    public double NearPlane { get; set; } = .02;
    public double FarPlane { get; set; } = 10000;
}
