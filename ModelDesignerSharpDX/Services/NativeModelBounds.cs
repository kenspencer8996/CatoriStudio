using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
namespace ModelDesignerSharpDX.Services;
public static class NativeModelBounds
{
    public static Rect3D Measure(Element3D element)
    {
        var bounds = Rect3D.Empty;
        if (element is MeshGeometryModel3D mesh && mesh.Geometry?.Positions is { } positions)
        {
            foreach (var point in positions)
            {
                bounds.Union(new Point3D(point.X, point.Y, point.Z));
            }
        }
        if (element is GroupModel3D group)
        {
            foreach (var child in group.Children)
            {
                bounds.Union(Measure(child));
            }
        }
        return bounds.IsEmpty ? bounds : element.Transform.TransformBounds(bounds);
    }
}
