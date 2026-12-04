using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using Color4 = HelixToolkit.Maths.Color4;
namespace ModelDesignerSharpDX.Controls;
public sealed class DroneChargingBase3D : GroupModel3D
{
    private readonly PhongMaterial indicator;
    public const double PlatformHeight=.24;
    public Point3D LandingPoint => Transform.Transform(new Point3D(0,PlatformHeight,0));
    public DroneChargingState State { get; private set; }
    private readonly DroneColorGroup basePaint = new(Colors.DimGray);
    public Color BaseColor { get => basePaint.Color; set => basePaint.Color = value; }
    private readonly DroneColorGroup platformPaint = new(Color.FromRgb(42,55,68));
    public Color PlatformColor { get => platformPaint.Color; set => platformPaint.Color = value; }
    private readonly DroneColorGroup markingPaint = new(Colors.Gold);
    public Color MarkingColor { get => markingPaint.Color; set => markingPaint.Color = value; }
    private readonly DroneColorGroup targetPaint = new(Colors.White);
    public Color TargetColor { get => targetPaint.Color; set => targetPaint.Color = value; }
    public DroneChargingBase3D()
    {
        basePaint.Add(DroneParts.Box(this,4.5,.18,4.5,0,0,0,Colors.DimGray));
        platformPaint.Add(DroneParts.Box(this,4.2,.06,4.2,0,.18,0,Color.FromRgb(42,55,68)));
        foreach(double x in new[]{-1.85,1.85})
            markingPaint.Add(DroneParts.Box(this,.09,.006,3.8,x,.24,0,Colors.Gold));
        foreach(double z in new[]{-1.85,1.85})
            markingPaint.Add(DroneParts.Box(this,3.8,.006,.09,0,.24,z,Colors.Gold));
        foreach(double x in new[]{-.55,.55})
        {
            markingPaint.Add(DroneParts.Box(this,.15,.004,1.15,x,.24,0,Colors.Goldenrod));
            targetPaint.Add(DroneParts.Box(this,.12,.004,.55,x,.245,0,Colors.White));
        }
        targetPaint.Add(DroneParts.Box(this,1.1,.004,.12,0,.245,0,Colors.White));
        var lamp=DroneParts.Box(this,.65,.10,.25,0,.24,2,Colors.LimeGreen);
        indicator=(PhongMaterial)lamp.Material;
        SetState(DroneChargingState.Available);
    }
    public void SetState(DroneChargingState state)
    {
        var color=state switch { DroneChargingState.Available=>new Color4(0,1,0,1), DroneChargingState.Occupied=>new Color4(1,.6f,0,1), DroneChargingState.Charging=>new Color4(0,.6f,1,1), _=>throw new ArgumentOutOfRangeException(nameof(state)) };
        indicator.DiffuseColor=color;
        indicator.EmissiveColor=color;
        State=state;
    }
}
