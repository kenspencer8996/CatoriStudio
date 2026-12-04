using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Services;
public interface IWorldPathProvider
{
    IReadOnlyList<Point3D> Centerline { get; }
}
