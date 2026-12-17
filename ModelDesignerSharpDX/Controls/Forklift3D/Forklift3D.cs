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

using static ModelDesignerSharpDX.Controls.LogisticsGeometry;

public class Forklift3D : GroupModel3D, IKeyframeAnimatable, IWorldPathAnchor
{
    public const string AssetReference = "builtin:forklift";
    public Color BodyColor { get; set; } = Colors.Goldenrod;
    public Rect3D LocalBounds => new(-4,-2.5,0,12,5,12);
    public Point3D GetPathAnchor(Point3D defaultAnchor)
    {
        return new Point3D(defaultAnchor.X, defaultAnchor.Y, LocalBounds.Z);
    }
    private const double WheelRadius = 1;
    private readonly TranslateTransform3D lift = new();
    public GroupModel3D Cargo { get; } = new();
    public Point3D LoadPoint => new(5.7,0,.42 + lift.OffsetZ);
    public Forklift3D() => Rebuild();
    public List<string> GetActions() => new() { "RaiseForks", "LowerForks", "SetForkHeight(double)", "SetWheelAngle(double)" };
    public void SetForkHeight(double feet) => lift.OffsetZ = Math.Clamp(feet,0,7);
    public void AttachCargo(Element3D part) { if(Cargo.Children.Count != 0) throw new InvalidOperationException("Forks already loaded"); Cargo.Children.Add(part); }
    public void DetachCargo(Element3D part) => Cargo.Children.Remove(part);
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
        var command = new KeyframeCommand(element.GetProperty("Action").GetString()!, element);
        double? value = command.TryGet("Value", out _) ? command.Number("Value", minimum: double.MinValue, maximum: double.MaxValue)
            : command.TryGet("Angle", out _) ? command.Number("Angle", minimum: double.MinValue, maximum: double.MaxValue) : null;
        Execute(command.Action, value);
    }

    private void Execute(string action,double? value)
    {
        switch(action)
        {
            case "RaiseForks":
                SetForkHeight(7);
                break;
            case "LowerForks":
                SetForkHeight(0);
                break;
            case "SetForkHeight":
            case "SetForkHeight(double)":
                SetForkHeight(Required(value));
                break;
            case "SetWheelAngle":
            case "SetWheelAngle(double)":
                SetWheelAngle(Required(value));
                break;
            default:
                throw new ArgumentException($"Unknown action: {action}");
        }
    }
    private static double Required(double? value) => value is double v && double.IsFinite(v) ? v : throw new ArgumentException("Finite Value required");
    private GroupModel3D Group(Transform3D? transform = null)
    {
        var g = new GroupModel3D { Transform = transform ?? Transform3D.Identity }; Children.Add(g); return g;
    }
    private readonly List<AxisAngleRotation3D> wheels = new();
    public void SetWheelAngle(double angle) { foreach(var wheel in wheels) wheel.Angle = angle; }
    private void Wheel(double x,double y,double z,double radius,double width)
    {
        var rotation = new AxisAngleRotation3D(new Vector3D(0,1,0),0); wheels.Add(rotation);
        var g = Group(new RotateTransform3D(rotation,x,y,z));
        Cylinder(g,new V((float)x,(float)(y-width/2),(float)z),new V((float)x,(float)(y+width/2),(float)z),radius,Material(Colors.Black));
        Cylinder(g,new V((float)x,(float)(y-width/2-.02),(float)z),new V((float)x,(float)(y+width/2+.02),(float)z),radius*.55,Material(Colors.Silver));
        Box(g,x+radius*.28,y+Math.Sign(y)*(width/2+.04),z,radius*.35,.05,.13,Material(Colors.DarkSlateGray));
    }
    // Call from the existing path engine with signed distance traveled in feet.
    public void AdvanceWheels(double distanceFeet) { wheelAngle = (wheelAngle + distanceFeet / WheelRadius * 180 / Math.PI) % 360; SetWheelAngle(wheelAngle); }
    private double wheelAngle;
    private GroupModel3D? previousCarriage;
    public void Rebuild()
    {
        previousCarriage?.Children.Remove(Cargo);
        Children.Clear(); wheels.Clear();
        var body=Material(BodyColor); var steel=Material(Colors.Silver); var dark=Material(Colors.DarkSlateGray);
        Box(this,-.7,0,1.6,6.6,3.8,1.5,body);
        Box(this,-2.5,0,2.7,2.7,3.8,2,body);
        Box(this,-.3,0,2.65,1.5,2.8,.7,dark);
        Box(this,-.8,0,3.3,.3,2.8,1.2,dark);
        foreach(double x in new[]{-2.7,2.2}) foreach(double y in new[]{-1.8,1.8}) Box(this,x,y,4.2,.2,.2,4.8,dark);
        Box(this,-.25,0,6.65,5.4,4,.22,body);
        Box(this,0,0,6.95,.7,.7,.38,Material(Colors.Orange));
        foreach(double y in new[]{-1.3,1.3}) { Box(this,3.1,y,5.8,.45,.45,10.4,dark); Box(this,3.5,y,5.8,.22,.22,10.4,steel); }
        Box(this,3.1,0,10.8,.5,3.1,.4,dark);
        var carriage=Group(lift); previousCarriage=carriage;
        Box(carriage,3.7,0,1.25,.35,3.5,2,dark);
        foreach(double y in new[]{-.95,.95}) { Box(carriage,4,y,.95,.35,.32,1.4,steel); Box(carriage,6,y,.25,4,.32,.3,steel); }
        Cargo.Transform = new TranslateTransform3D(5.7,0,.4); carriage.Children.Add(Cargo);
        foreach(double x in new[]{-2.5,2.1}) foreach(double y in new[]{-2,2}) Wheel(x,y,1,1,.9);
        SetWheelAngle(wheelAngle);
    }
}
