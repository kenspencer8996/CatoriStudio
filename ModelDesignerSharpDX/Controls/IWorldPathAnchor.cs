using System.Windows.Media.Media3D;

namespace ModelDesignerSharpDX.Controls;

public interface IWorldPathAnchor
{
    Point3D GetPathAnchor(Point3D defaultAnchor);
}
