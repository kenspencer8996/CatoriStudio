using System.Windows.Media.Media3D;

namespace ModelDesignerSharpDX.Models;

public sealed class SceneObjectProperties
{
    public string Name { get; }
    public Point3D Position { get; }
    public string PositionCaption { get; }
    public double? SizeX { get; }
    public double? SizeY { get; }
    public double? SizeZ { get; }

    public SceneObjectProperties(string name, Point3D position, Rect3D bounds, bool parentCoordinates)
    {
        Name = name;
        Position = position;
        PositionCaption = parentCoordinates ? "Position (feet, parent coordinates)" : "Position (feet, scene coordinates)";
        SizeX = bounds.IsEmpty ? null : bounds.SizeX;
        SizeY = bounds.IsEmpty ? null : bounds.SizeY;
        SizeZ = bounds.IsEmpty ? null : bounds.SizeZ;
    }
}
