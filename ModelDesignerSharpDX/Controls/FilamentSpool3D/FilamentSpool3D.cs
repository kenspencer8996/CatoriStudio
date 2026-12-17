using System;
using System.Numerics;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using MeshGeometry3D = HelixToolkit.SharpDX.MeshGeometry3D;
using Color = System.Windows.Media.Color;

namespace ModelDesignerSharpDX.Controls;

// Z-up, feet. Spool lies flat on its lower flange.
public sealed class FilamentSpool3D : GroupModel3D
{
    public const string AssetReference = "builtin:filamentspool";
    public const double Diameter = 8.0 / 12.0;
    public const double Height = 3.0 / 12.0;
    public Rect3D LocalBounds => new(-Diameter / 2, -Diameter / 2, 0, Diameter, Diameter, Height);
    public Point3D PickupPoint => new(0, 0, Height);
    private readonly PhongMaterial filamentMaterial = Material(Colors.DodgerBlue);
    public Color FilamentColor
    {
        set => filamentMaterial.DiffuseColor = new(value.ScR, value.ScG, value.ScB, value.ScA);
    }

    public FilamentSpool3D()
    {
        var flange = Material(Color.FromRgb(48, 53, 60));
        var core = Material(Color.FromRgb(70, 75, 82));
        const double bore = 0.085;
        const double hub = 0.125;
        const double flangeThickness = 0.025;
        AddRing(bore, Diameter / 2, 0, flangeThickness, flange);
        AddRing(bore, Diameter / 2, Height - flangeThickness, Height, flange);
        AddRing(bore, hub, flangeThickness, Height - flangeThickness, core);
        // Narrow annular bands suggest the wound filament without a costly helix mesh.
        const int turns = 24;
        double pitch = (Height - 2 * flangeThickness) / turns;
        for (int i = 0; i < turns; i++)
        {
            double z = flangeThickness + i * pitch;
            AddRing(hub, 0.295, z, z + pitch * 0.92, filamentMaterial);
        }
    }

    private static PhongMaterial Material(Color color) => new()
    {
        DiffuseColor = new(color.ScR, color.ScG, color.ScB, color.ScA)
    };

    private void AddRing(double inner, double outer, double bottom, double top, PhongMaterial material)
    {
        var mesh = new MeshGeometry3D { Positions = new(), Normals = new(), Indices = new() };
        const int segments = 48;
        for (int i = 0; i < segments; i++)
        {
            double a = 2 * Math.PI * i / segments;
            double b = 2 * Math.PI * (i + 1) / segments;
            Vector3 ob0 = Point(outer, a, bottom), ob1 = Point(outer, b, bottom);
            Vector3 ot0 = Point(outer, a, top), ot1 = Point(outer, b, top);
            Vector3 ib0 = Point(inner, a, bottom), ib1 = Point(inner, b, bottom);
            Vector3 it0 = Point(inner, a, top), it1 = Point(inner, b, top);
            Quad(mesh, ob0, ob1, ot1, ot0);
            Quad(mesh, ib1, ib0, it0, it1);
            Quad(mesh, ot0, ot1, it1, it0);
            Quad(mesh, ob1, ob0, ib0, ib1);
        }
        Children.Add(new MeshGeometryModel3D { Geometry = mesh, Material = material });
    }

    private static Vector3 Point(double radius, double angle, double z) =>
        new((float)(radius * Math.Cos(angle)), (float)(radius * Math.Sin(angle)), (float)z);

    private static void Quad(MeshGeometry3D mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        int index = mesh.Positions.Count;
        mesh.Positions.Add(a);
        mesh.Positions.Add(b);
        mesh.Positions.Add(c);
        mesh.Positions.Add(d);
        for (int i = 0; i < 4; i++) mesh.Normals.Add(normal);
        mesh.Indices.Add(index);
        mesh.Indices.Add(index + 1);
        mesh.Indices.Add(index + 2);
        mesh.Indices.Add(index);
        mesh.Indices.Add(index + 2);
        mesh.Indices.Add(index + 3);
    }
}
