using System.Numerics;
using HelixToolkit.Geometry;
using HelixToolkit.SharpDX;
using HelixToolkit.Maths;
using HelixToolkit.Wpf.SharpDX;

namespace ModelDesignerSharpDX.Geometry;

public static class ComponentMesh
{
    public static PhongMaterial Material(float r, float g, float b)
    {
        return new PhongMaterial { DiffuseColor = new Color4(r, g, b, 1), AmbientColor = new Color4(r * 0.3f, g * 0.3f, b * 0.3f, 1) };
    }
    public static void Box(GroupModel3D group, string name, double x, double y, double z, double width, double depth, double height, PhongMaterial material)
    {
        group.Children.Add(PrimitiveGeometry.Box(name, new Vector3((float)x, (float)y, (float)z), (float)width, (float)depth, (float)height, material));
    }
    public static void Cylinder(GroupModel3D group, string name, Vector3 first, Vector3 second, double radius, PhongMaterial material)
    {
        var mesh = new MeshBuilder();
        mesh.AddCylinder(first, second, (float)radius, 24, true, true);
        group.Children.Add(new MeshGeometryModel3D { Name = name, Geometry = mesh.ToMeshGeometry3D(), Material = material });
    }
}
