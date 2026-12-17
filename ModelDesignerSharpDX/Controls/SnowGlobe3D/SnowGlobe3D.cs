using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using CatoriInterfaces;
using HelixToolkit.Wpf.SharpDX;
using DxMesh = HelixToolkit.SharpDX.MeshGeometry3D;
using Color = System.Windows.Media.Color;

namespace ModelDesignerSharpDX.Controls;

// Z-up, feet. Six-inch diameter globe on a two-inch base.
public sealed class SnowGlobe3D : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:snowglobe";
    public static Rect3D ProductBounds => new(-.27, -.27, 0, .54, .54, .65);
    public Rect3D LocalBounds => ProductBounds;
    public GroupModel3D Base { get; } = new();
    public GroupModel3D Globe { get; } = new();
    public GroupModel3D Figurine { get; } = new();
    public GroupModel3D Liquid { get; } = new();
    public GroupModel3D Snow { get; } = new();
    private readonly PhongMaterial baseMaterial = Material(Colors.BurlyWood);
    private static readonly Color RawColor = Colors.BurlyWood;
    public SnowGlobe3D()
    {
        AddCylinder(Base, .27, 0, .055, baseMaterial);
        AddCylinder(Base, .25, .055, .13, baseMaterial);
        AddCylinder(Base, .26, .13, .16, baseMaterial);
        var white = Material(Colors.WhiteSmoke);
        var black = Material(Colors.Black);
        var orange = Material(Colors.Orange);
        var red = Material(Colors.Firebrick);
        AddSphere(Figurine, new(0,0,.235f), .075, white);
        AddSphere(Figurine, new(0,0,.34f), .057, white);
        AddSphere(Figurine, new(0,0,.425f), .044, white);
        AddSphere(Figurine, new(-.016f,-.039f,.435f), .006, black);
        AddSphere(Figurine, new(.016f,-.039f,.435f), .006, black);
        AddSphere(Figurine, new(0,-.046f,.422f), .012, orange);
        AddCylinder(Figurine,.057,.462,.474,black);
        AddCylinder(Figurine,.035,.474,.515,black);
        AddCylinder(Figurine,.059,.365,.38,red);
        AddSphere(Globe,new(0,0,.40f),.25,Material(Color.FromArgb(42,205,230,255)),true,2.85);
        // A faint blue inner volume approximates water; not a fluid simulation.
        AddSphere(Liquid,new(0,0,.40f),.244,Material(Color.FromArgb(20,125,195,245)),true,2.85);
        var random = new Random(42);
        for(int i=0;i<48;i++)
        {
            Vector3 p;
            do { p = new((float)(random.NextDouble()*.44-.22),(float)(random.NextDouble()*.44-.22),(float)(random.NextDouble()*.44-.22)); }
            while(p.LengthSquared() > .22f*.22f || (Math.Abs(p.X)<.085 && Math.Abs(p.Y)<.085));
            AddSphere(Snow,p+new Vector3(0,0,.40f),.0035,white,false,Math.PI,8,5);
        }
        Children.Add(Base);
        Reset();
    }

    private void Show(GroupModel3D group) { if (!Children.Contains(group)) Children.Add(group); }
    private void Hide(GroupModel3D group) { if (Children.Contains(group)) Children.Remove(group); }
    public void ShowBase() { Hide(Figurine); Hide(Globe); Hide(Liquid); Hide(Snow); }
    public void PaintBase() => PaintBase(Colors.Firebrick);
    public void PaintBase(Color color) => baseMaterial.DiffuseColor = new(color.ScR,color.ScG,color.ScB,color.ScA);
    public void InstallFigurine() => Show(Figurine);
    public void InstallGlobe() => Show(Globe);
    public void FillLiquid() => Show(Liquid);
    public void AddSnow() => Show(Snow);
    public void ShowFinished() { PaintBase(); InstallFigurine(); InstallGlobe(); FillLiquid(); AddSnow(); }
    public void Reset() { ShowBase(); PaintBase(RawColor); }
    public List<string> GetActions() => new() { "ShowBase", "PaintBase", "InstallFigurine", "InstallGlobe", "FillLiquid", "AddSnow", "ShowFinished", "Reset" };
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
        if (element.ValueKind == JsonValueKind.Array) { foreach(var item in element.EnumerateArray()) ExecuteElement(item); return; }
        if (element.ValueKind == JsonValueKind.String) { Execute(element.GetString()!, null); return; }
        if (element.TryGetProperty("Actions",out var actions)) { ExecuteElement(actions); return; }
        string? color = element.TryGetProperty("Color",out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
        Execute(element.GetProperty("Action").GetString()!,color);
    }
    private void Execute(string action,string? color)
    {
        switch(action)
        {
            case "ShowBase": ShowBase(); break;
            case "PaintBase": if(color == null) PaintBase(); else PaintBase((Color)ColorConverter.ConvertFromString(color)); break;
            case "InstallFigurine": InstallFigurine(); break;
            case "InstallGlobe": InstallGlobe(); break;
            case "FillLiquid": FillLiquid(); break;
            case "AddSnow": AddSnow(); break;
            case "ShowFinished": ShowFinished(); break;
            case "Reset": Reset(); break;
            default: throw new ArgumentException($"Unknown snow globe action: {action}");
        }
    }
    private static PhongMaterial Material(Color c) => new() { DiffuseColor = new(c.ScR,c.ScG,c.ScB,c.ScA) };
    private static void AddCylinder(GroupModel3D group,double radius,double bottom,double top,PhongMaterial material)
    {
        var mesh = new DxMesh { Positions = new(), Normals = new(), Indices = new() };
        for(int i=0;i<48;i++)
        {
            double a=2*Math.PI*i/48,b=2*Math.PI*(i+1)/48;
            Vector3 p=Ring(radius,a,bottom),q=Ring(radius,b,bottom),r=Ring(radius,b,top),s=Ring(radius,a,top);
            Triangle(mesh,p,q,r); Triangle(mesh,p,r,s);
            Triangle(mesh,new(0,0,(float)top),s,r);
            Triangle(mesh,new(0,0,(float)bottom),q,p);
        }
        group.Children.Add(new MeshGeometryModel3D { Geometry=mesh, Material=material });
    }
    private static Vector3 Ring(double r,double a,double z) => new((float)(r*Math.Cos(a)),(float)(r*Math.Sin(a)),(float)z);
    private static void Triangle(DxMesh mesh,Vector3 a,Vector3 b,Vector3 c)
    {
        Vector3 n=Vector3.Normalize(Vector3.Cross(b-a,c-a));
        int index=mesh.Positions.Count;
        foreach(var p in new[]{a,b,c}) { mesh.Positions.Add(p); mesh.Normals.Add(n); }
        mesh.Indices.Add(index); mesh.Indices.Add(index+1); mesh.Indices.Add(index+2);
    }
    private static void AddSphere(GroupModel3D group,Vector3 center,double radius,PhongMaterial material,bool transparent=false,double maxTheta=Math.PI,int slices=48,int stacks=24)
    {
        var mesh = new DxMesh { Positions = new(), Normals = new(), Indices = new() };
        for(int j=0;j<=stacks;j++)
        {
            double theta=maxTheta*j/stacks;
            for(int i=0;i<=slices;i++)
            {
                double phi=2*Math.PI*i/slices;
                Vector3 n=new((float)(Math.Sin(theta)*Math.Cos(phi)),(float)(Math.Sin(theta)*Math.Sin(phi)),(float)Math.Cos(theta));
                mesh.Normals.Add(n); mesh.Positions.Add(center+n*(float)radius);
            }
        }
        for(int j=0;j<stacks;j++) for(int i=0;i<slices;i++)
        {
            int a=j*(slices+1)+i,b=a+slices+1;
            mesh.Indices.Add(a); mesh.Indices.Add(b); mesh.Indices.Add(a+1);
            mesh.Indices.Add(a+1); mesh.Indices.Add(b); mesh.Indices.Add(b+1);
        }
        group.Children.Add(new MeshGeometryModel3D { Geometry=mesh, Material=material, IsTransparent=transparent });
    }
}
