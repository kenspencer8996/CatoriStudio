using System;
using System.Collections.Generic;
using System.Numerics;
using System.Windows.Media.Media3D;
using HelixToolkit.Geometry;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
namespace ModelDesignerSharpDX.Controls;

public sealed class Pallet3D : GroupModel3D
{
    public const string AssetReference = "builtin:pallet";
    public const double Length = 4.0;
    public const double Width = 40.0 / 12.0;
    public const double Height = 0.5;
    public double MaximumCargoHeight { get; set; } = 4.0;
    public double Gap { get; set; } = 0.025;
    public Rect3D LocalBounds => new(-Length / 2, -Width / 2, 0, Length, Width, Height);
    public GroupModel3D Cargo { get; } = new();
    private readonly Dictionary<Element3D, Rect3D> occupied = new();
    public int PartCount => occupied.Count;

    public Pallet3D()
    {
        var mesh = new MeshBuilder();
        // Three stringers, with fork channels between them.
        for (int i = -1; i <= 1; i++)
            mesh.AddBox(new Vector3(0, (float)(i * (Width / 2 - 0.125)), 0.25f), 4f, 0.25f, 0.3f);
        // Top deck boards.
        for (int i = 0; i < 7; i++)
            mesh.AddBox(new Vector3((float)(-Length / 2 + (i + 0.5) * Length / 7), 0, 0.45f), 0.49f, (float)Width, 0.1f);
        // Bottom deck boards.
        for (int i = -1; i <= 1; i++)
            mesh.AddBox(new Vector3(i * 1.7f, 0, 0.05f), 0.6f, (float)Width, 0.1f);
        Children.Add(new MeshGeometryModel3D
        {
            Geometry = mesh.ToMesh().ToMeshGeometry3D(),
            Material = new PhongMaterial { DiffuseColor = new Color4(0.65f, 0.43f, 0.23f, 1f) }
        });
        Children.Add(Cargo);
    }

    // Bounds must include the part's scale and orientation, but not its world translation.
    // Call before detaching the part from its previous owner.
    public bool TryFindPlacement(Rect3D bounds, out Vector3D offset)
    {
        offset = default;
        if (bounds.IsEmpty || !double.IsFinite(bounds.SizeX) || !double.IsFinite(bounds.SizeY) || !double.IsFinite(bounds.SizeZ) || bounds.SizeX <= 0 || bounds.SizeY <= 0 || bounds.SizeZ <= 0 || !double.IsFinite(Gap) || Gap < 0 || !double.IsFinite(MaximumCargoHeight)) return false;
        var xs = new SortedSet<double> { -Length / 2 };
        var ys = new SortedSet<double> { -Width / 2 };
        var zs = new SortedSet<double> { Height };
        foreach (var box in occupied.Values)
        {
            xs.Add(box.X + box.SizeX + Gap);
            ys.Add(box.Y + box.SizeY + Gap);
            zs.Add(box.Z + box.SizeZ);
        }
        foreach (double z in zs)
        foreach (double y in ys)
        foreach (double x in xs)
        {
            var candidate = new Rect3D(x, y, z, bounds.SizeX, bounds.SizeY, bounds.SizeZ);
            if (x + bounds.SizeX > Length / 2 + 1e-8 || y + bounds.SizeY > Width / 2 + 1e-8 || z + bounds.SizeZ > Height + MaximumCargoHeight + 1e-8) continue;
            bool blocked = false;
            bool supported = Math.Abs(z - Height) < 1e-8;
            foreach (var box in occupied.Values)
            {
                if (Overlaps(candidate, box)) { blocked = true; break; }
                // Conservative stacking: one underlying part must support the entire footprint.
                if (Math.Abs(box.Z + box.SizeZ - z) < 1e-8 && x >= box.X - 1e-8 && y >= box.Y - 1e-8 && x + bounds.SizeX <= box.X + box.SizeX + 1e-8 && y + bounds.SizeY <= box.Y + box.SizeY + 1e-8) supported = true;
            }
            if (blocked || !supported) continue;
            offset = new Vector3D(x - bounds.X, y - bounds.Y, z - bounds.Z);
            return true;
        }
        return false;
    }

    // Part must be detached from its old scene parent before calling.
    // orientationAndScale must exclude world translation and use pallet-local axes.
    public bool TryAddPart(Element3D part, Rect3D bounds, Transform3D orientationAndScale)
    {
        if (part == null || part == this || part == Cargo || occupied.ContainsKey(part) || !TryFindPlacement(bounds, out var offset)) return false;
        var transform = new Transform3DGroup();
        transform.Children.Add(orientationAndScale.Clone());
        transform.Children.Add(new TranslateTransform3D(offset));
        var previous = part.Transform;
        part.Transform = transform;
        try { Cargo.Children.Add(part); }
        catch { part.Transform = previous; throw; }
        occupied.Add(part, new Rect3D(bounds.X + offset.X, bounds.Y + offset.Y, bounds.Z + offset.Z, bounds.SizeX, bounds.SizeY, bounds.SizeZ));
        return true;
    }

    // Remove top cargo first to avoid leaving unsupported parts.
    public bool TryRemovePart(Element3D part)
    {
        if (!occupied.TryGetValue(part, out var box)) return false;
        foreach (var other in occupied.Values)
            if (Math.Abs(other.Z - box.Z - box.SizeZ) < 1e-8 && other.X < box.X + box.SizeX && other.X + other.SizeX > box.X && other.Y < box.Y + box.SizeY && other.Y + other.SizeY > box.Y) return false;
        Cargo.Children.Remove(part);
        occupied.Remove(part);
        return true;
    }

    private static bool Overlaps(Rect3D a, Rect3D b) =>
        a.X < b.X + b.SizeX - 1e-8 && a.X + a.SizeX > b.X + 1e-8 &&
        a.Y < b.Y + b.SizeY - 1e-8 && a.Y + a.SizeY > b.Y + 1e-8 &&
        a.Z < b.Z + b.SizeZ - 1e-8 && a.Z + a.SizeZ > b.Z + 1e-8;
}
