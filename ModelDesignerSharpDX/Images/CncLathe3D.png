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

public class CncLathe3D : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:cnclathe";
    public Color BodyColor { get; set; } = Colors.SteelBlue;
    public Rect3D LocalBounds => new(-5,-2.5,0,10,5,7);
    private readonly TranslateTransform3D tool = new();
    private readonly AxisAngleRotation3D chuck = new(new Vector3D(1,0,0),0);
    public CncLathe3D() => Rebuild();
    public List<string> GetActions() => new() { "SetToolX(double)", "SetToolY(double)", "SetChuckAngle(double)", "StartChuck", "StopChuck" };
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
            case "SetToolX": tool.OffsetX = Math.Clamp(Required(value),-1.2,1.2); break;
            case "SetToolY": tool.OffsetY = Math.Clamp(Required(value),0,.65); break;
            case "SetChuckAngle": chuck.Angle = Required(value); break;
            case "StartChuck": StartRotation(); break;
            case "StopChuck": StopRotation(); break;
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
        if(lastFrame is TimeSpan previous) chuck.Angle = (chuck.Angle + Math.Clamp((frame.RenderingTime-previous).TotalSeconds,0,.1)*360)%360;
        lastFrame=frame.RenderingTime;
    }
    public void Rebuild()
    {
        StopRotation();
        Children.Clear();
        var body=Material(BodyColor); var steel=Material(Colors.Silver); var dark=Material(Colors.DarkSlateGray);
        Box(this,0,0,.8,10,5,1.6,body);
        Box(this,0,2.25,3.8,10,.5,6,body);
        Box(this,0,0,6.7,10,5,.6,body);
        Box(this,-3.8,0,3.8,2.4,4.6,4.4,body);
        Box(this,4.7,0,3.8,.6,4.6,4.4,body);
        Box(this,0,0,2,7,3.5,.45,steel);
        var c = Moving(new RotateTransform3D(chuck,new Point3D(0,0,4)));
        Cylinder(c,new V(-2.6f,0,4),new V(-2.05f,0,4),1.15,steel);
        Cylinder(c,new V(-2.05f,0,4),new V(.8f,0,4),.55,steel);
        for(int i=0;i<3;i++) { double a=i*2*Math.PI/3; Box(c,-1.95,.83*Math.Cos(a),4+.83*Math.Sin(a),.35,.35,.35,dark); }
        var t=Moving(tool);
        Box(t,1.1,-1.45,2.65,1.7,1.4,.8,steel);
        Box(t,1.1,-1.45,3.55,.8,.8,1.2,body);
        Box(t,.6,-.95,4,.85,.8,.25,dark);
        Panel(4.25,-2.2,5.1);
    }
}
