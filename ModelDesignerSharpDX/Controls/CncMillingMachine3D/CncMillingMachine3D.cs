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

public class CncMillingMachine3D : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:cncmillingmachine";
    public Color BodyColor { get; set; } = Colors.SteelBlue;
    public Rect3D LocalBounds => new(-4,-3,0,8,6,8);
    private readonly TranslateTransform3D table = new(), head = new();
    private readonly AxisAngleRotation3D spindle = new(new Vector3D(0,0,1),0);
    public CncMillingMachine3D() => Rebuild();
    public List<string> GetActions() => new() { "SetTableX(double)", "SetTableY(double)", "SetHeadHeight(double)", "SetSpindleAngle(double)", "StartSpindle", "StopSpindle" };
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
            case "SetTableX": table.OffsetX = Math.Clamp(Required(value),-1,1); break;
            case "SetTableY": table.OffsetY = Math.Clamp(Required(value),-.6,.6); break;
            case "SetHeadHeight": head.OffsetZ = Math.Clamp(Required(value),-1.2,0); break;
            case "SetSpindleAngle": spindle.Angle = Required(value); break;
            case "StartSpindle": StartRotation(); break;
            case "StopSpindle": StopRotation(); break;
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
    private bool running;
    private TimeSpan? lastFrame;
    private void StartRotation() { if(running) return; running=true; lastFrame=null; CompositionTarget.Rendering += Render; }
    private void StopRotation() { running=false; CompositionTarget.Rendering -= Render; lastFrame=null; }
    private void Render(object? sender, EventArgs e)
    {
        if(e is not RenderingEventArgs frame) return;
        if(lastFrame is TimeSpan previous) spindle.Angle = (spindle.Angle + Math.Clamp((frame.RenderingTime-previous).TotalSeconds,0,.1)*360)%360;
        lastFrame=frame.RenderingTime;
    }
    public void Rebuild()
    {
        StopRotation();
        Children.Clear();
        var body=Material(BodyColor); var steel=Material(Colors.Silver); var dark=Material(Colors.DarkSlateGray);
        Box(this,0,0,.65,8,6,1.3,body);
        Box(this,0,2.65,4.3,8,.5,6,body);
        Box(this,0,0,7.65,8,6,.7,body);
        foreach(double x in new[]{-3.75,3.75}) Box(this,x,0,4.4,.5,6,6.2,body);
        var t = Moving(table);
        Box(t,0,0,2.1,4.8,3.6,.65,steel);
        for(int i=0;i<5;i++) Box(t,0,-1.4+i*.7,2.44,4.6,.09,.03,dark);
        Box(t,0,0,2.85,1.8,1.6,.8,steel);
        var h = Moving(head);
        Box(h,0,0,5.9,2,2,2,body);
        var s = new GroupModel3D { Transform = new RotateTransform3D(spindle) }; h.Children.Add(s);
        Cylinder(s,new V(0,0,4.1f),new V(0,0,5.1f),.38,steel);
        Cylinder(s,new V(0,0,3.65f),new V(0,0,4.2f),.13,dark);
        Box(s,.25,0,4.6,.18,.18,.6,dark);
        Panel(3.1,-2.7,5.5);
    }
}
