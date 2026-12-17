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

public sealed class ConveyorOffloader3D : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:conveyoroffloader";
    public Rect3D LocalBounds { get; } = new(-2.1, -1.45, 0, 4.2, 2.9, 1.65);
    public Point3D EntrancePoint => new(-1.8, 0, 1.5);
    public Point3D ExitPoint => new(1.8, 0, 1.5);
    public GroupModel3D Cargo { get; } = new();
    public double BeltSpeed { get; private set; } = 1;
    public bool IsRunning => timer.IsEnabled;
    private readonly DispatcherTimer timer;
    private readonly Stopwatch clock = new();
    private readonly List<TranslateTransform3D> marks = new();
    private double phase;
    private readonly PhongMaterial blue = Material(20, 135, 210);
    private readonly PhongMaterial dark = Material(35, 40, 46);
    private readonly PhongMaterial steel = Material(160, 170, 180);
    private readonly PhongMaterial green = Material(45, 145, 75);
    private readonly PhongMaterial stripe = Material(65, 165, 95);
    private static PhongMaterial Material(byte r, byte g, byte b) => new() { DiffuseColor = new(r/255f,g/255f,b/255f,1f) };
    public ConveyorOffloader3D()
    {
        timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
        timer.Tick += Tick;
        AddBox(new(0,0,.48),4,2.65,.65,0,blue,this);
        AddBox(new(0,0,.16),4.2,2.8,.18,0,dark,this);
        AddBox(new(0,0,1.04),3.9,2.65,.45,0,dark,this);
        AddBox(new(0,0,1.42),3.6,2.25,.16,0,green,this);
        foreach(double y in new[]{-1.25,1.25})
        {
            AddBox(new(0,y,1.38),4, .18,.36,0,steel,this);
            foreach(double x in new[]{-1.3,1.3})
            {
                var wheel = new MeshGeometryModel3D { Geometry = Cylinder(.22,.33,.33,false), Material = dark };
                var t = new Transform3DGroup();
                t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),90)));
                t.Children.Add(new TranslateTransform3D(x,y-.11,.33));
                wheel.Transform=t; Children.Add(wheel);
            }
        }
        foreach(double x in new[]{-1.8,1.8})
        {
            var roller = new MeshGeometryModel3D { Geometry=Cylinder(2.25,.13,.13,false), Material=dark };
            var t=new Transform3DGroup();
            t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),90)));
            t.Children.Add(new TranslateTransform3D(x,-1.125,1.37));
            roller.Transform=t; Children.Add(roller);
        }
        for(int i=0;i<12;i++)
        {
            var mark=new GroupModel3D();
            AddBox(new(0,0,1.501),.025,2.2,.002,0,stripe,mark);
            var t=new TranslateTransform3D(-1.65+i*.3,0,0);
            mark.Transform=t; marks.Add(t); Children.Add(mark);
        }
        Children.Add(Cargo);
    }
    public List<string> GetActions() => new() { "StartBelt", "StopBelt", "ReverseBelt", "SetBeltSpeed(double)" };
    public void StartBelt() { if(timer.IsEnabled)return; clock.Restart(); timer.Start(); }
    public void StopBelt() { timer.Stop(); clock.Stop(); }
    public void ReverseBelt() => BeltSpeed=-BeltSpeed;
    public void SetBeltSpeed(double speed) { if(!double.IsFinite(speed))throw new ArgumentOutOfRangeException(nameof(speed)); BeltSpeed=speed; }
    private void Tick(object? sender, EventArgs e)
    {
        phase=(phase+BeltSpeed*clock.Elapsed.TotalSeconds)%3.6; clock.Restart();
        for(int i=0;i<marks.Count;i++) marks[i].OffsetX=-1.8+((.15+i*.3+phase)%3.6+3.6)%3.6;
    }
    public void AttachCargo(Element3D cargo) => Cargo.Children.Add(cargo);
    public void DetachCargo(Element3D cargo) => Cargo.Children.Remove(cargo);
    public Point3D GetPathPoint(double fraction) => new(-1.8+3.6*Math.Clamp(fraction,0,1),0,1.5);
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
            case "StartBelt": StartBelt(); break;
            case "StopBelt": StopBelt(); break;
            case "ReverseBelt": ReverseBelt(); break;
            case "SetBeltSpeed": case "SetBeltSpeed(double)": SetBeltSpeed(value ?? throw new ArgumentException("Speed required")); break;
            default: throw new ArgumentException($"Unknown action: {action}");
        }
    }
    private void AddBox(Point3D p, double x, double y, double z, double angle, PhongMaterial material, GroupModel3D parent)
    {
        var mesh = new DxMesh { Positions = new(), Indices = new(), Normals = new() };
        float a = (float)x / 2, b = (float)y / 2, c = (float)z / 2;
        Vector3[] v = { new(-a,-b,-c),new(a,-b,-c),new(a,b,-c),new(-a,b,-c),new(-a,-b,c),new(a,-b,c),new(a,b,c),new(-a,b,c) };
        int[,] faces = {{3,2,1,0},{4,5,6,7},{0,1,5,4},{1,2,6,5},{2,3,7,6},{3,0,4,7}};
        for (int i=0;i<6;i++) Quad(mesh,v[faces[i,0]],v[faces[i,1]],v[faces[i,2]],v[faces[i,3]]);
        var t = new Transform3DGroup();
        t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),angle)));
        t.Children.Add(new TranslateTransform3D(p.X,p.Y,p.Z));
        parent.Children.Add(new MeshGeometryModel3D { Geometry=mesh, Material=material, Transform=t });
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
