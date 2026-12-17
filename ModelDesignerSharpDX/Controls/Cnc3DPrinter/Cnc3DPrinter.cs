using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using CatoriInterfaces;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.SharpDX;
using V = System.Numerics.Vector3;
using Color = System.Windows.Media.Color;
using MeshGeometry3D = HelixToolkit.SharpDX.MeshGeometry3D;

namespace ModelDesignerSharpDX.Controls;

using static ModelDesignerSharpDX.Controls.CncGeometry;

public class Cnc3DPrinter : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:cnc3dprinter";
    public Color BodyColor { get; set; } = Colors.SteelBlue;
    public Rect3D LocalBounds => new(-3,-3,0,6,6,8);
    private readonly TranslateTransform3D gantry = new(), head = new(), bed = new();
    private readonly List<MeshGeometryModel3D> layers = new();
    public Cnc3DPrinter() => Rebuild();
    public List<string> GetActions() => new() { "SetHeadX(double)", "SetHeadY(double)", "SetHeadZ(double)", "SetBedHeight(double)", "AddLayer", "ClearPrint" };
    public void ExecuteKeyframe(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        string input = json.Trim();
        if (input[0] != '{' && input[0] != '[' && input[0] != '"')
        {
            Execute(input, null);
            return;
        }
        using var document = JsonDocument.Parse(input);
        ExecuteElement(document.RootElement);
    }

    private void ExecuteElement(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var action in element.EnumerateArray()) ExecuteElement(action);
            return;
        }
        if (element.ValueKind == JsonValueKind.String)
        {
            Execute(element.GetString()!, null);
            return;
        }
        if (element.TryGetProperty("Actions", out var actions))
        {
            ExecuteElement(actions);
            return;
        }
        Execute(element.GetProperty("Action").GetString()!,
            element.TryGetProperty("Value", out var value) ? value.GetDouble() : null);
    }

    private void Execute(string action, double? value)
    {
        switch(action)
        {
            case "SetHeadX": head.OffsetX = Math.Clamp(Required(value),-1.8,1.8); break;
            case "SetHeadY": gantry.OffsetY = Math.Clamp(Required(value),-1.8,1.8); break;
            case "SetHeadZ": gantry.OffsetZ = Math.Clamp(Required(value),-3,0); break;
            case "SetBedHeight": bed.OffsetZ = Math.Clamp(Required(value),0,1); break;
            case "AddLayer": AddLayer(); break;
            case "ClearPrint": ClearPrint(); break;
            default: throw new ArgumentException($"Unknown action: {action}");
        }
    }
    private static double Required(double? value) => value is double v && double.IsFinite(v) ? v : throw new ArgumentException("Finite Value required");
    private GroupModel3D Moving(Transform3D transform)
    {
        var group = new GroupModel3D { Transform = transform };
        Children.Add(group);
        return group;
    }
    private void Panel(double x, double y, double z)
    {
        Box(this,x,y,z,.8,.35,1.3,Material(Colors.DimGray));
        Box(this,x,y-.19,z+.25,.62,.06,.48,Material(Colors.LightSkyBlue));
        for(int i=0;i<3;i++) Box(this,x-.22+i*.22,y-.20,z-.3,.12,.08,.12,Material(Colors.LightGray));
    }
    private GroupModel3D buildPlatform = null!;
    public Color PrintColor { get; set; } = Colors.Orange;
    private void AddLayer()
    {
        if(layers.Count>=30) return;
        layers.Add(Box(buildPlatform,0,0,1.725+layers.Count*.1,1.5,1.5,.1,Material(PrintColor)));
    }
    private void ClearPrint() { foreach(var layer in layers) buildPlatform.Children.Remove(layer); layers.Clear(); }
    public void Rebuild()
    {
        layers.Clear();
        Children.Clear();
        var body=Material(BodyColor); var steel=Material(Colors.Silver); var dark=Material(Colors.DarkSlateGray);
        Box(this,0,0,.5,6,6,1,body);
        foreach(double x in new[]{-2.8,2.8}) foreach(double y in new[]{-2.8,2.8}) Box(this,x,y,4.4,.35,.35,6.8,dark);
        foreach(double y in new[]{-2.8,2.8}) Box(this,0,y,7.7,6,.35,.5,body);
        foreach(double x in new[]{-2.8,2.8}) Box(this,x,0,7.7,.35,6,.5,body);
        var b=Moving(bed); buildPlatform=b;
        Box(b,0,0,1.5,4.5,4.5,.35,steel);
        var g=Moving(gantry);
        Box(g,0,0,5.7,5.5,.35,.35,steel);
        var h=new GroupModel3D { Transform=head }; g.Children.Add(h);
        Box(h,0,0,5.45,.8,.85,.85,body);
        Cylinder(h,new V(0,0,4.8f),new V(0,0,5.1f),.13,steel);
        Panel(2.4,-2.65,2.2);
    }
}
