namespace Catori.Studio.Dev.Data.Entities;

public sealed class ViewWorldModelEntity
{
    public Guid InstanceId { get; set; } = Guid.NewGuid();
    public long ViewId { get; set; }
    public string Name { get; set; } = "";
    public string ModelPath { get; set; } = "";
    public bool SourceYUp { get; set; } = true;
    public bool IsVisible { get; set; } = true;
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public double RotationX { get; set; }
    public double RotationY { get; set; }
    public double RotationZ { get; set; }
    public double ScaleX { get; set; } = 1;
    public double ScaleY { get; set; } = 1;
    public double ScaleZ { get; set; } = 1;
}
