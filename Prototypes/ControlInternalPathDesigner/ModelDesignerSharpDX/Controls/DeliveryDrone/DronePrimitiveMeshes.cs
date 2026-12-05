using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.SharpDX;
using HelixToolkit.Maths;
using System.Numerics;
using System.Windows.Media.Media3D;
using HelixToolkit.Geometry;
using HelixToolkit;
using Color = System.Windows.Media.Color;
using MeshGeometry3D = HelixToolkit.SharpDX.MeshGeometry3D;
namespace ModelDesignerSharpDX.Controls;
public static class DronePrimitiveMeshes
{
    public static MeshGeometry3D Box(double width, double height, double depth)
    {
        Validate(width, height, depth);
        var mesh = new MeshGeometry3D { Positions = new Vector3Collection(), Normals = new Vector3Collection(), Indices = new IntCollection() };
        double x = width / 2;
        double z = depth / 2;
        Point3D[] p = [new(-x, 0, -z), new(x, 0, -z), new(x, height, -z), new(-x, height, -z), new(-x, 0, z), new(x, 0, z), new(x, height, z), new(-x, height, z)];
        Face(mesh, p[0], p[3], p[2], p[1]);
        Face(mesh, p[4], p[5], p[6], p[7]);
        Face(mesh, p[0], p[4], p[7], p[3]);
        Face(mesh, p[1], p[2], p[6], p[5]);
        Face(mesh, p[3], p[7], p[6], p[2]);
        Face(mesh, p[0], p[1], p[5], p[4]);
        return mesh;
    }
    public static MeshGeometry3D Cylinder(double radius, double height, int sides = 32)
    {
        Validate(radius, height, 1);
        if (sides < 3)
        {
            throw new ArgumentOutOfRangeException(nameof(sides));
        }
        var mesh = new MeshGeometry3D { Positions = new Vector3Collection(), Normals = new Vector3Collection(), Indices = new IntCollection() };
        for (int index = 0; index < sides; index++)
        {
            double a = index * 2 * Math.PI / sides;
            double b = (index + 1) * 2 * Math.PI / sides;
            var p = new Point3D(radius * Math.Cos(a), 0, radius * Math.Sin(a));
            var q = new Point3D(radius * Math.Cos(b), 0, radius * Math.Sin(b));
            var pt = new Point3D(p.X, height, p.Z);
            var qt = new Point3D(q.X, height, q.Z);
            Face(mesh, p, pt, qt, q);
            Triangle(mesh, new Point3D(0, height, 0), qt, pt);
            Triangle(mesh, new Point3D(0, 0, 0), p, q);
        }
        return mesh;
    }
    public static MeshGeometryModel3D Model(MeshGeometry3D mesh, Color color)
    {
        var material = new PhongMaterial
        {
            DiffuseColor = new Color4(color.ScR, color.ScG, color.ScB, 1),
            SpecularColor = new Color4(1, 1, 1, 1),
            SpecularShininess = 35
        };
        return new MeshGeometryModel3D { Geometry = mesh, Material = material, CullMode = SharpDX.Direct3D11.CullMode.None };
    }
    private static void Face(MeshGeometry3D mesh, Point3D a, Point3D b, Point3D c, Point3D d)
    {
        Triangle(mesh, a, b, c);
        Triangle(mesh, a, c, d);
    }
    private static void Triangle(MeshGeometry3D mesh, Point3D a, Point3D b, Point3D c)
    {
        int start = mesh.Positions.Count;
        Vector3D normal = Vector3D.CrossProduct(b - a, c - a);
        normal.Normalize();
        mesh.Positions.Add(new Vector3((float)a.X, (float)a.Y, (float)a.Z));
        mesh.Positions.Add(new Vector3((float)b.X, (float)b.Y, (float)b.Z));
        mesh.Positions.Add(new Vector3((float)c.X, (float)c.Y, (float)c.Z));
        mesh.Normals.Add(new Vector3((float)normal.X, (float)normal.Y, (float)normal.Z));
        mesh.Normals.Add(new Vector3((float)normal.X, (float)normal.Y, (float)normal.Z));
        mesh.Normals.Add(new Vector3((float)normal.X, (float)normal.Y, (float)normal.Z));
        mesh.Indices.Add(start);
        mesh.Indices.Add(start + 1);
        mesh.Indices.Add(start + 2);
    }
    private static void Validate(double width, double height, double depth)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || !double.IsFinite(depth) || width <= 0 || height <= 0 || depth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Dimensions must be positive and finite.");
        }
    }
}
