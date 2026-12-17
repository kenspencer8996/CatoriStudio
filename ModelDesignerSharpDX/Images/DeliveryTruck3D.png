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

public class DeliveryTruck3D : GroupModel3D, IKeyframeAnimatable
{
    public const string AssetReference = "builtin:deliverytruck";
    public Color BodyColor { get; set; } = Colors.SteelBlue;
    public Color BoxColor { get; set; } = Colors.WhiteSmoke;
    public Rect3D LocalBounds => new(-15,-8,0,27,16,11);
    public Rect3D CargoBounds => new(-10.7,-3.7,3.05,15.4,7.4,7.4);
    public Point3D LoadingPoint => new(-11,0,3.05);
    private const double WheelRadius = 1.55;
    private readonly AxisAngleRotation3D leftDoor = new(new Vector3D(0,0,1),0);
    private readonly AxisAngleRotation3D rightDoor = new(new Vector3D(0,0,1),0);
    public GroupModel3D Cargo { get; } = new();
    public DeliveryTruck3D() => Rebuild();
    public List<string> GetActions() => new() { "OpenRearDoors", "CloseRearDoors", "SetDoorAngle(double)", "SetWheelAngle(double)" };
    public void SetDoorAngle(double degrees) { double a=Math.Clamp(degrees,0,110); leftDoor.Angle=a; rightDoor.Angle=-a; }
    public void AttachCargo(Element3D part) => Cargo.Children.Add(part);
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
        Execute(element.GetProperty("Action").GetString()!,
            element.TryGetProperty("Value", out var value) ? value.GetDouble() : null);
    }

    private void Execute(string action,double? value)
    {
        switch(action) {
            case "OpenRearDoors": SetDoorAngle(100); break;
            case "CloseRearDoors": SetDoorAngle(0); break;
            case "SetDoorAngle": SetDoorAngle(Required(value)); break;
            case "SetWheelAngle": SetWheelAngle(Required(value)); break;
            default: throw new ArgumentException($"Unknown action: {action}");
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
    public void Rebuild()
    {
        Children.Remove(Cargo); Children.Clear(); wheels.Clear();
        var body=Material(BodyColor); var shell=Material(BoxColor); var dark=Material(Colors.DarkSlateGray); var glass=Material(Colors.LightSteelBlue); var steel=Material(Colors.Silver);
        Box(this,0,0,2.3,23,6.5,.7,dark);
        Box(this,8,0,3.8,7,7.8,2.8,body);
        Box(this,7.5,0,6.3,5.8,7.8,2.3,body);
        Box(this,10.43,0,6.4,.09,6.8,1.65,glass);
        foreach(double y in new[]{-3.94,3.94}) Box(this,8,y,6.4,3.5,.09,1.65,glass);
        Box(this,11.55,0,2.8,.35,8,.55,steel);
        foreach(double y in new[]{-2.8,2.8}) Box(this,11.51,y,4.1,.08,1.2,.65,Material(Colors.LightYellow));
        Box(this,0,0,2.85,22,8,.4,steel); // floor under cab and box
        Box(this,-3,0,10.6,16,8,.3,shell);
        foreach(double y in new[]{-3.85,3.85}) Box(this,-3,y,6.75,16,.3,7.4,shell);
        Box(this,4.85,0,6.75,.3,8,7.4,shell);
        var left=Group(new RotateTransform3D(leftDoor,-11,-3.85,0));
        var right=Group(new RotateTransform3D(rightDoor,-11,3.85,0));
        Box(left,-11,-1.925,6.75,.22,3.85,7.4,shell);
        Box(right,-11,1.925,6.75,.22,3.85,7.4,shell);
        Box(left,-11.16,-.35,6.3,.12,.2,1.4,steel);
        Box(right,-11.16,.35,6.3,.12,.2,1.4,steel);
        foreach(double y in new[]{-3.5,3.5}) Box(this,-11.1,y,2.6,.15,.6,.35,Material(Colors.Red));
        foreach(double x in new[]{-7.7,7.8}) foreach(double y in new[]{-3.35,3.35}) Wheel(x,y,1.55,1.55,1.1);
        Children.Add(Cargo); SetWheelAngle(wheelAngle);
    }
}
