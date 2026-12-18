using CatoriInterfaces;
using HelixToolkit.Wpf.SharpDX;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Color = System.Windows.Media.Color;
using MeshGeometry3D = HelixToolkit.SharpDX.MeshGeometry3D;

namespace ModelDesignerSharpDX.Controls;

// Feet, Z-up. The spinner travels flat on the conveyor, with Z=0 at its bottom.
public sealed class FidgetSpinner3D : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:fidgetspinner";
    public const double Radius = 1.60 / 12.0;
    public const double Diameter = 2 * Radius;
    public const double BodyThickness = 0.32 / 12.0;
    public const double Height = 0.44 / 12.0;
    private const double BoreRadius = 0.44 / 12.0;
    private const int Segments = 120;

    private readonly GroupModel3D blank = new();
    private readonly GroupModel3D body = new();
    private readonly GroupModel3D bearing = new();
    private readonly GroupModel3D caps = new();

    private readonly PhongMaterial bodyMaterial = Material(Colors.Silver);
    private readonly PhongMaterial capMaterial = Material(Colors.HotPink);
    private Color paintColor = Color.FromRgb(154, 80, 211);
    private bool isPainted;

    public Rect3D LocalBounds => new(-Radius, -Radius, 0, Diameter, Diameter, Height);
    public Point3D PickupPoint => new(0, 0, Height);

    public Color PaintColor
    {
        get => paintColor;
        set
        {
            paintColor = value;
            if (isPainted)
            {
                SetColor(bodyMaterial, value);
            }
        }
    }

    public Color CapColor
    {
        set => SetColor(capMaterial, value);
    }

    public FidgetSpinner3D()
    {
        Children.Add(blank);
        Children.Add(body);
        Children.Add(bearing);
        Children.Add(caps);

        var raw = Material(Color.FromRgb(182, 187, 194));
        var steel = Material(Color.FromRgb(190, 198, 208));
        var darkSteel = Material(Color.FromRgb(63, 70, 84));

        // Raw round billet. Milling replaces it with one continuous,
        // three-lobed mesh with a genuine center bore.
        blank.Children.Add(Model(Extrude(0, 0, BodyThickness, _ => Radius), raw));
        body.Children.Add(Model(Extrude(BoreRadius, 0, BodyThickness, BodyRadius), bodyMaterial));

        // Bearing occupies the bore; the darker inner surface suggests a seal.
        bearing.Children.Add(Model(Extrude(0.20 / 12.0, 0, BodyThickness, _ => BoreRadius), steel));
        bearing.Children.Add(Model(Extrude(0.24 / 12.0, BodyThickness, BodyThickness + 0.015 / 12.0,
            _ => 0.38 / 12.0), darkSteel));

        // The lathe-made caps fit into the center opening. The lower cap
        // is recessed so adding the caps never moves the conveyor contact point.
        caps.Children.Add(Model(Extrude(0, 0, 0.055 / 12.0, _ => 0.20 / 12.0), capMaterial));
        caps.Children.Add(Model(Extrude(0, BodyThickness, Height - 0.025 / 12.0,
            _ => 0.30 / 12.0), capMaterial));
        caps.Children.Add(Model(Extrude(0, Height - 0.025 / 12.0, Height,
            _ => 0.26 / 12.0), steel));

        ShowBlank();
    }

    public void ShowBlank()
    {
        spinTimer?.Stop();
        body.Transform = Transform3D.Identity;
        isPainted = false;
        SetColor(bodyMaterial, Colors.Silver);
        blank.Visibility = Visibility.Visible;
        body.Visibility = Visibility.Collapsed;
        bearing.Visibility = Visibility.Collapsed;
        caps.Visibility = Visibility.Collapsed;
    }

    public void MillBody()
    {
        ShowBlank();
        blank.Visibility = Visibility.Collapsed;
        body.Visibility = Visibility.Visible;
    }

    public void PaintBody()
    {
        EnsureBody();
        isPainted = true;
        SetColor(bodyMaterial, PaintColor);
    }

    public void InstallBearing()
    {
        EnsureBody();
        bearing.Visibility = Visibility.Visible;
    }

    public void InstallCaps()
    {
        InstallBearing();
        caps.Visibility = Visibility.Visible;
    }

    public void ShowFinished()
    {
        PaintBody();
        InstallCaps();
    }

    public void Reset() => ShowBlank();

    private void EnsureBody()
    {
        if (blank.Visibility == Visibility.Visible)
        {
            MillBody();
        }
    }

    public List<string> GetActions() => new()
    {
        "ShowBlank", "MillBody", "PaintBody",
        "InstallBearing", "InstallCaps", 
        "ShowFinished", "Reset", "TestSpin"
    };

    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);

        foreach (var command in commands)
        {
            switch (command.Action.ToLowerInvariant())
            {
                case "showblank":
                    ShowBlank();
                    break;
                case "millbody":
                    MillBody();
                    break;
                case "paintbody":
                    PaintBody();
                    break;
                case "installbearing":
                    InstallBearing();
                    break;
                case "installcaps":
                    InstallCaps();
                    break;
                case "showfinished":
                    ShowFinished();
                    break;
                case "reset":
                    Reset();
                    break;
                case "testspin":
                    TestSpin();
                    break;
            }
        }
    }
    private DispatcherTimer? spinTimer;

    public void TestSpin(double seconds = 3)
    {
        if (caps.Visibility != Visibility.Visible)
            return;

        spinTimer?.Stop();
        var watch = Stopwatch.StartNew();

        spinTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };

        spinTimer.Tick += (_, _) =>
        {
            double t = Math.Min(
                watch.Elapsed.TotalSeconds / seconds, 1.0);

            double angle = 360 * 6 * (1 - Math.Pow(1 - t, 2));

            body.Transform = new RotateTransform3D(
                new AxisAngleRotation3D(
                    new Vector3D(0, 0, 1), angle));

            if (t >= 1)
                spinTimer.Stop();
        };

        spinTimer.Start();
    }
    // Smooth symmetric profile, rather than three overlapping disks.
    private static double BodyRadius(double angle)
    {
        double lobe = (1.0 + Math.Cos(3.0 * angle)) / 2.0;
        return Radius * (0.53 + 0.47 * lobe);
    }

    private static PhongMaterial Material(Color color) => new()
    {
        DiffuseColor = new(color.ScR, color.ScG, color.ScB, 1),
        SpecularColor = new(0.85f, 0.85f, 0.85f, 1),
        SpecularShininess = 35
    };

    private static void SetColor(PhongMaterial material, Color color)
    {
        material.DiffuseColor = new(color.ScR, color.ScG, color.ScB, 1);
    }

    private static MeshGeometryModel3D Model(MeshGeometry3D mesh, PhongMaterial material) =>
        new() { Geometry = mesh, Material = material };

    // Watertight extruded disk or ring. All winding is outward.
    private static MeshGeometry3D Extrude(double inner, double bottom, double top,
        Func<double, double> outer)
    {
        var mesh = new MeshGeometry3D
        {
            Positions = new(),
            Normals = new(),
            Indices = new()
        };

        var bottomCenter = new Vector3(0, 0, (float)bottom);
        var topCenter = new Vector3(0, 0, (float)top);

        for (int i = 0; i < Segments; i++)
        {
            double a = 2 * Math.PI * i / Segments;
            double b = 2 * Math.PI * ((i + 1) % Segments) / Segments;
            Vector3 ob0 = Point(outer(a), a, bottom);
            Vector3 ob1 = Point(outer(b), b, bottom);
            Vector3 ot0 = Point(outer(a), a, top);
            Vector3 ot1 = Point(outer(b), b, top);

            Quad(mesh, ob0, ob1, ot1, ot0);

            if (inner > 0)
            {
                Vector3 ib0 = Point(inner, a, bottom);
                Vector3 ib1 = Point(inner, b, bottom);
                Vector3 it0 = Point(inner, a, top);
                Vector3 it1 = Point(inner, b, top);
                Quad(mesh, ib1, ib0, it0, it1);
                Quad(mesh, ot0, ot1, it1, it0);
                Quad(mesh, ob1, ob0, ib0, ib1);
            }
            else
            {
                Triangle(mesh, topCenter, ot0, ot1);
                Triangle(mesh, bottomCenter, ob1, ob0);
            }
        }

        return mesh;
    }

    private static Vector3 Point(double radius, double angle, double z) =>
        new((float)(radius * Math.Cos(angle)), (float)(radius * Math.Sin(angle)), (float)z);

    private static void Quad(MeshGeometry3D mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Triangle(mesh, a, b, c);
        Triangle(mesh, a, c, d);
    }

    private static void Triangle(MeshGeometry3D mesh, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        int index = mesh.Positions.Count;
        mesh.Positions.Add(a);
        mesh.Positions.Add(b);
        mesh.Positions.Add(c);
        mesh.Normals.Add(normal);
        mesh.Normals.Add(normal);
        mesh.Normals.Add(normal);
        mesh.Indices.Add(index);
        mesh.Indices.Add(index + 1);
        mesh.Indices.Add(index + 2);
    }
}

