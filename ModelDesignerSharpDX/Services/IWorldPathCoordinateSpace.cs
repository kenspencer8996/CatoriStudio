using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Services;
public interface IWorldPathCoordinateSpace
{
    Matrix3D Transform { get; }
    event Action? Changed;
}
