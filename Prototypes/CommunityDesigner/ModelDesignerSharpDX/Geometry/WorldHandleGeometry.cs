using System.Numerics;
using HelixToolkit.Geometry;
using HelixToolkit.SharpDX;

namespace ModelDesignerSharpDX.Geometry;

public static class WorldHandleGeometry
{
    public static HelixToolkit.SharpDX.MeshGeometry3D Cube { get; } = CreateCube();
    private static HelixToolkit.SharpDX.MeshGeometry3D CreateCube()
    {
        var builder = new MeshBuilder();
        builder.AddBox(Vector3.Zero, 1, 1, 1);
        return builder.ToMesh().ToMeshGeometry3D();
    }
}
