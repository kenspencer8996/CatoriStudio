using System.Numerics;
using HelixToolkit.Geometry;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Geometry;

public static class PrimitiveGeometry
{
    // All dimensions are metres; Z is up. Geometry is authored at its final size.
    public static MeshGeometryModel3D Box(string name, Vector3 center, float width, float depth, float height, PhongMaterial material)
    {
        var builder = new MeshBuilder();
        builder.AddBox(center, width, depth, height);
        return new MeshGeometryModel3D
        {
            Name = name,
            Geometry = builder.ToMesh().ToMeshGeometry3D(),
            Material = material
        };
    }

    public static MeshGeometryModel3D Sphere(string name, Vector3 center, float radius, PhongMaterial material)
    {
        var builder = new MeshBuilder();
        builder.AddSphere(center, radius);
        return new MeshGeometryModel3D
        {
            Name = name,
            Geometry = builder.ToMesh().ToMeshGeometry3D(),
            Material = material
        };
    }
}
