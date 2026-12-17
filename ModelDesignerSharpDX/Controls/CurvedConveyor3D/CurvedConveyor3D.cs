using System;
using System.Collections.Generic;
using System.Diagnostics;
using Vector3 = System.Numerics.Vector3;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HelixToolkit.SharpDX;
using CatoriInterfaces;
using System.Text.Json;
using HelixToolkit.Wpf.SharpDX;
using DxMesh = HelixToolkit.SharpDX.MeshGeometry3D;
using Color = System.Windows.Media.Color;

namespace ModelDesignerSharpDX.Controls;

public sealed class CurvedConveyor3D : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:curvedconveyor";
    public double Radius { get; }
    public double Width { get; }
    public double Height { get; }
    public double CurveAngle { get; }
    public bool LeftHand { get; }
    public Rect3D LocalBounds { get; private set; }
    public double RollerSpeed { get; private set; } = 1.0;
    public bool IsRunning => timer.IsEnabled;
    private readonly List<AxisAngleRotation3D> rotations = new();
    private readonly DispatcherTimer timer;
    private readonly Stopwatch clock = new();
    private double phase;
    private const double RollerRadius = 0.085;
    private readonly PhongMaterial steel = Material(95, 105, 115);
    private readonly PhongMaterial yellow = Material(245, 190, 20);
    private readonly PhongMaterial dark = Material(42, 48, 55);
    private double Sweep => CurveAngle * Math.PI / 180;
    private double Sign => LeftHand ? 1 : -1;
    public Point3D EntrancePoint => PointAt(0, Radius, Height);
    public Point3D ExitPoint => PointAt(Sweep, Radius, Height);

    public CurvedConveyor3D() : this(5, 2.5, 3, 90, true) { }

    public CurvedConveyor3D(double radius, double width, double height, double angle, bool leftHand)
    {
        if (!double.IsFinite(radius) || !double.IsFinite(width) || !double.IsFinite(height) || !double.IsFinite(angle) || width < 0.5 || radius <= width / 2 + 0.2 || height < 0.5 || angle < 15 || angle > 180 || radius > 100 || width > 20 || height > 30)
            throw new ArgumentOutOfRangeException(nameof(radius), "Invalid conveyor dimensions.");
        Radius = radius; Width = width; Height = height; CurveAngle = angle; LeftHand = leftHand;
        timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
        timer.Tick += Tick;
        Build();
    }

    private static PhongMaterial Material(byte r, byte g, byte b) => new() { DiffuseColor = new(r / 255f, g / 255f, b / 255f, 1f) };
    private Point3D PointAt(double a, double r, double z) => new(r * Math.Sin(a), Sign * (Radius - r * Math.Cos(a)), z);
    public Point3D GetPathPoint(double fraction) => PointAt(Math.Clamp(fraction, 0, 1) * Sweep, Radius, Height);
    public List<Point3D> GetPathPoints(int segments = 24)
    {
        if (segments < 1) throw new ArgumentOutOfRangeException(nameof(segments));
        var result = new List<Point3D>();
        for (int i = 0; i <= segments; i++) result.Add(GetPathPoint((double)i / segments));
        return result;
    }
    public List<string> GetActions() => new() { "StartRollers", "StopRollers", "ReverseRollers", "SetRollerSpeed(double)" };
    public void ExecuteKeyframe(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        string input = json.Trim();
        if (input[0] != '{' && input[0] != '[' && input[0] != '"') { Execute(input, null); return; }
        using var doc = JsonDocument.Parse(input);
        ExecuteElement(doc.RootElement);
    }
    private void ExecuteElement(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array) { foreach (var item in element.EnumerateArray()) ExecuteElement(item); return; }
        if (element.ValueKind == JsonValueKind.String) { Execute(element.GetString()!, null); return; }
        if (element.TryGetProperty("Actions", out var actions)) { ExecuteElement(actions); return; }
        double? value = element.TryGetProperty("Value", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : element.TryGetProperty("Angle", out var a) && a.ValueKind == JsonValueKind.Number ? a.GetDouble() : null;
        Execute(element.GetProperty("Action").GetString()!, value);
    }
    private void Execute(string action, double? value)
    {
        switch (action)
        {
            case "StartRollers": StartRollers(); break;
            case "StopRollers": StopRollers(); break;
            case "ReverseRollers": ReverseRollers(); break;
            case "SetRollerSpeed": case "SetRollerSpeed(double)": SetRollerSpeed(value ?? throw new ArgumentException("Speed required")); break;
            default: throw new ArgumentException($"Unknown action: {action}");
        }
    }
    public void StartRollers() { if (timer.IsEnabled) return; clock.Restart(); timer.Start(); }
    public void StopRollers() { timer.Stop(); clock.Stop(); }
    public void SetRollerSpeed(double feetPerSecond)
    {
        if (!double.IsFinite(feetPerSecond)) throw new ArgumentOutOfRangeException(nameof(feetPerSecond));
        RollerSpeed = feetPerSecond;
    }
    public void ReverseRollers() => RollerSpeed = -RollerSpeed;
    private void Tick(object? sender, EventArgs e)
    {
        double dt = clock.Elapsed.TotalSeconds; clock.Restart();
        AdvanceRollers(dt);
    }
    public void AdvanceRollers(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds < 0) return;
        phase = (phase - Sign * RollerSpeed * seconds / (RollerRadius * Radius / (Radius + Width / 2)) * 180 / Math.PI) % 360;
        foreach (var rotation in rotations) rotation.Angle = phase;
    }
    private void Build()
    {
        double inner = Radius - Width / 2, outer = Radius + Width / 2;
        int count = Math.Max(3, (int)Math.Ceiling(outer * Sweep / 0.24));
        double small = RollerRadius * inner / outer;
        for (int i = 0; i < count; i++)
        {
            double a = Sweep * (i + 0.5) / count;
            Point3D p = PointAt(a, inner, Height - RollerRadius);
            Point3D q = PointAt(a, outer, Height - RollerRadius);
            Vector3D axis = q - p; axis.Normalize();
            // Local roller axis is X. A dark longitudinal stripe makes rotation visible.
            var roller = new GroupModel3D();
            roller.Children.Add(new MeshGeometryModel3D { Geometry = Cylinder(Width, small, RollerRadius, false), Material = steel });
            roller.Children.Add(new MeshGeometryModel3D { Geometry = Cylinder(Width, small, RollerRadius, true), Material = dark });
            var spin = new AxisAngleRotation3D(new Vector3D(1, 0, 0), 0);
            rotations.Add(spin);
            var transforms = new Transform3DGroup();
            transforms.Children.Add(new RotateTransform3D(spin));
            transforms.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), Math.Atan2(axis.Y, axis.X) * 180 / Math.PI)));
            transforms.Children.Add(new TranslateTransform3D(p.X, p.Y, p.Z));
            roller.Transform = transforms;
            Children.Add(roller);
        }
        foreach (double r in new[] { inner - 0.07, outer + 0.07 })
        {
            int n = Math.Max(8, (int)Math.Ceiling(Sweep * r / 0.2));
            for (int i = 0; i < n; i++)
            {
                Point3D p = PointAt(Sweep * i / n, r, Height - 0.09);
                Point3D q = PointAt(Sweep * (i + 1) / n, r, Height - 0.09);
                Vector3D d = q - p;
                AddBox(new Point3D((p.X + q.X) / 2, (p.Y + q.Y) / 2, p.Z), d.Length + 0.025, 0.12, 0.22, Math.Atan2(d.Y, d.X) * 180 / Math.PI, yellow);
            }
            int legs = Math.Max(2, (int)Math.Ceiling(Sweep * Radius / 4) + 1);
            for (int i = 0; i < legs; i++) AddBox(PointAt(Sweep * i / (legs - 1), r, (Height - 0.2) / 2), 0.13, 0.13, Height - 0.2, 0, dark);
        }
        double minX = double.PositiveInfinity, minY = minX, maxX = double.NegativeInfinity, maxY = maxX;
        for (int i = 0; i <= 720; i++) foreach (double r in new[] { inner - 0.2, outer + 0.2 })
        {
            Point3D p = PointAt(Sweep * i / 720, r, 0);
            minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X); minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
        }
        LocalBounds = new Rect3D(minX - 0.15, minY - 0.15, 0, maxX - minX + 0.3, maxY - minY + 0.3, Height + 0.03);
    }
    private void AddBox(Point3D p, double x, double y, double z, double angle, PhongMaterial material)
    {
        var mesh = new DxMesh { Positions = new(), Indices = new(), Normals = new() };
        float a = (float)x / 2, b = (float)y / 2, c = (float)z / 2;
        Vector3[] v = { new(-a,-b,-c),new(a,-b,-c),new(a,b,-c),new(-a,b,-c),new(-a,-b,c),new(a,-b,c),new(a,b,c),new(-a,b,c) };
        int[,] faces = {{3,2,1,0},{4,5,6,7},{0,1,5,4},{1,2,6,5},{2,3,7,6},{3,0,4,7}};
        for (int i=0;i<6;i++) Quad(mesh,v[faces[i,0]],v[faces[i,1]],v[faces[i,2]],v[faces[i,3]]);
        var t = new Transform3DGroup();
        t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),angle)));
        t.Children.Add(new TranslateTransform3D(p.X,p.Y,p.Z));
        Children.Add(new MeshGeometryModel3D { Geometry=mesh, Material=material, Transform=t });
    }
    private static DxMesh Cylinder(double length, double r0, double r1, bool stripe)
    {
        var m = new DxMesh { Positions = new(), Indices = new(), Normals = new() };
        int n = 16;
        Vector3 P(double x,double r,double a) => new((float)x,(float)(r*Math.Cos(a)),(float)(r*Math.Sin(a)));
        for(int i=0;i<n;i++)
        {
            if(stripe && i!=0) continue;
            double a=2*Math.PI*i/n,b=2*Math.PI*(i+1)/n;
            double extra=stripe?0.001:0;
            var p=P(0,r0+extra,a); var q=P(0,r0+extra,b); var r=P(length,r1+extra,b); var s=P(length,r1+extra,a);
            Quad(m,p,s,r,q);
            if(!stripe) { Triangle(m,new Vector3(0,0,0),q,p); Triangle(m,new Vector3((float)length,0,0),s,r); }
        }
        return m;
    }
    private static void Quad(DxMesh m,Vector3 a,Vector3 b,Vector3 c,Vector3 d) { Triangle(m,a,b,c); Triangle(m,a,c,d); }
    private static void Triangle(DxMesh m,Vector3 a,Vector3 b,Vector3 c)
    {
        var normal=Vector3.Normalize(Vector3.Cross(b-a,c-a));
        int i=m.Positions.Count;
        m.Positions.Add(a);m.Positions.Add(b);m.Positions.Add(c);
        m.Normals.Add(normal);m.Normals.Add(normal);m.Normals.Add(normal);
        m.Indices.Add(i);m.Indices.Add(i+1);m.Indices.Add(i+2);
    }
}
