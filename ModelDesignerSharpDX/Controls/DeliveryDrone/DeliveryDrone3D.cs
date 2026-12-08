using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
namespace ModelDesignerSharpDX.Controls;
public sealed class DeliveryDrone3D : GroupModel3D, IKeyframeAnimatable, IKeyframePlayback
{
        private readonly KeyframeTweenPlayer keyframeTweens = new();
    private bool keyframeUpdatesBound;
    public List<string> GetActions()
    {
        return new() { "DroneStartPropellers", "DroneStopPropellers", "DroneExtendGripper", "DroneRetractGripper", "DroneOpenGripper", "DroneCloseGripper" };
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        if (!keyframeUpdatesBound)
        {
            keyframeTweens.Stepped += Update;
            keyframeUpdatesBound = true;
        }
        foreach (var command in commands)
        {
            switch (command.Action.ToLowerInvariant())
            {
                case "dronestartpropellers":
                    StartPropellers(command.Number("Rpm", 1200, 0, 100000));
                    break;
                case "dronestoppropellers":
                    StopPropellers();
                    break;
                case "droneextendgripper":
                    ExtendGripper();
                    break;
                case "droneretractgripper":
                    RetractGripper();
                    break;
                case "droneopengripper":
                    OpenGripper();
                    break;
                case "droneclosegripper":
                    CloseGripper();
                    break;
            }
        }
        keyframeTweens.Continuous = PropellerRpm > 0;
        keyframeTweens.Run(2);
    }
    public void PauseKeyframes()
    {
        keyframeTweens.Pause();
    }
    public void ResumeKeyframes()
    {
        keyframeTweens.Resume();
    }
    public void ResetKeyframes()
    {
        keyframeTweens.Reset();
        StopPropellers();
        RetractGripper();
        OpenGripper();
        Update(2);
    }
    public const string AssetReference = "builtin:drone";

    private readonly GroupModel3D body = new();
    private readonly GroupModel3D[] rotors = new GroupModel3D[4];
    private readonly Point3D[] centers = new Point3D[4];
    private double phase;
    private readonly GroupModel3D gripper = new();
    private readonly GroupModel3D leftJaw = new();
    private readonly GroupModel3D rightJaw = new();
    private readonly GroupModel3D cargoSocket = new();
    private GroupModel3D? cargo;
    private GroupModel3D? cargoHome;
    private double extension, extensionTarget, opening = 1, openingTarget = 1;
    public bool HasCargo => cargo != null;
    public bool IsGripperExtended => extension >= .999;
    public bool IsGripperOpen => opening >= .999;
    public bool IsGripperClosed => opening <= .001;

    public double PropellerRpm { get; private set; }
    public Point3D CargoAttachmentPoint => Transform.Transform(body.Transform.Transform(new Point3D(0,.13-.65*extension,0)));
    private readonly DroneColorGroup bodyPaint = new(Color.FromRgb(235,240,245));
    public Color BodyColor { get => bodyPaint.Color; set => bodyPaint.Color = value; }
    private readonly DroneColorGroup accentPaint = new(Color.FromRgb(20,120,210));
    public Color AccentColor { get => accentPaint.Color; set => accentPaint.Color = value; }
    private readonly DroneColorGroup motorArmPaint = new(Color.FromRgb(36,45,55));
    public Color MotorArmColor { get => motorArmPaint.Color; set => motorArmPaint.Color = value; }
    private readonly DroneColorGroup propellerPaint = new(Color.FromRgb(36,45,55));
    public Color PropellerColor { get => propellerPaint.Color; set => propellerPaint.Color = value; }
    private readonly DroneColorGroup propellerTipPaint = new(Color.FromRgb(235,240,245));
    public Color PropellerTipColor { get => propellerTipPaint.Color; set => propellerTipPaint.Color = value; }
    private readonly DroneColorGroup landingGearPaint = new(Color.FromRgb(36,45,55));
    public Color LandingGearColor { get => landingGearPaint.Color; set => landingGearPaint.Color = value; }
    private readonly DroneColorGroup gripperPaint = new(Colors.Silver);
    public Color GripperColor { get => gripperPaint.Color; set => gripperPaint.Color = value; }
    public DeliveryDrone3D()
    {
        
        Children.Add(body);
        var shell=Color.FromRgb(235,240,245);
        var dark=Color.FromRgb(36,45,55);
        var blue=Color.FromRgb(20,120,210);
        bodyPaint.Add(DroneParts.Box(body,1.05,.38,.85,0,.45,0,shell));
        accentPaint.Add(DroneParts.Box(body,.78,.12,.65,0,.83,0,blue));
        motorArmPaint.Add(DroneParts.Box(body,.52,.07,.45,0,.38,0,dark));
        for(int i=0;i<4;i++)
        {
            double x=(i%2==0?-1:1)*1.15;
            double z=(i<2?-1:1)*1.15;
            double yaw=Math.Atan2(x,z)*180/Math.PI;
            motorArmPaint.Add(DroneParts.Box(body,.19,.15,Math.Sqrt(x*x+z*z),x/2,.65,z/2,dark,yaw));
            motorArmPaint.Add(DroneParts.Cylinder(body,.23,.26,x,.65,z,dark));
            accentPaint.Add(DroneParts.Cylinder(body,.12,.09,x,.91,z,blue));
            centers[i]=new Point3D(x,1,z);
            var rotor=new GroupModel3D();
            rotors[i]=rotor;
            body.Children.Add(rotor);
            propellerPaint.Add(DroneParts.Box(rotor,1.48,.035,.13,0,0,0,dark));
            propellerTipPaint.Add(DroneParts.Box(rotor,.19,.04,.13,.64,0,0,shell));
            propellerTipPaint.Add(DroneParts.Box(rotor,.19,.04,.13,-.64,0,0,shell));
            accentPaint.Add(DroneParts.Cylinder(rotor,.11,.09,0,0,0,blue));
            landingGearPaint.Add(DroneParts.Box(body,.10,.45,.10,x*.48,0,z*.40,dark));
            DroneParts.Cylinder(body,.10,.035,x,.60,z,z<0?Colors.Red:Colors.LimeGreen);
        }
        foreach(double x in new[]{-.55,.55})
            landingGearPaint.Add(DroneParts.Box(body,.16,.09,1.15,x,0,0,dark));
        body.Children.Add(gripper);
        gripper.Children.Add(leftJaw);
        gripper.Children.Add(rightJaw);
        gripper.Children.Add(cargoSocket);
        gripperPaint.Add(DroneParts.Box(gripper,.30,.12,.28,0,0,0,GripperColor));
        foreach (var jaw in new[] { leftJaw, rightJaw })
        {
            gripperPaint.Add(DroneParts.Box(jaw,.07,.25,.28,0,-.12,0,GripperColor));
            gripperPaint.Add(DroneParts.Box(jaw,.12,.05,.28,0,-.25,0,GripperColor));
        }
        Update(0);
    }
    public void ExtendGripper() => extensionTarget = 1;
    public void RetractGripper() => extensionTarget = 0;
    public void OpenGripper() => openingTarget = 1;
    public void CloseGripper() => openingTarget = 0;

    // Cargo must be a direct child of the supplied scene group.
    // Its origin is the pickup point; its local axes align with the drone on pickup.
    public void AttachCargo(GroupModel3D item, GroupModel3D scene)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(scene);
        if (HasCargo || !scene.Children.Contains(item)) throw new InvalidOperationException("Cargo must belong to the scene and the gripper must be empty.");
        scene.Children.Remove(item);
        item.Transform = Transform3D.Identity;
        cargoSocket.Children.Add(item);
        cargo = item;
        cargoHome = scene;
        CloseGripper();
    }

    // Root and cargoHome must share the same parent coordinate system;
    // cargoHome may have its own invertible transform.
    public void ReleaseCargo()
    {
        if (cargo == null || cargoHome == null) return;
        var matrix = cargo.Transform.Value;
        matrix.Append(cargoSocket.Transform.Value);
        matrix.Append(gripper.Transform.Value);
        matrix.Append(body.Transform.Value);
        matrix.Append(Transform.Value);
        var inverse = cargoHome.Transform.Value;
        if (!inverse.HasInverse) throw new InvalidOperationException("Cargo scene transform is singular.");
        inverse.Invert();
        matrix.Append(inverse);
        cargoSocket.Children.Remove(cargo);
        cargo.Transform = new MatrixTransform3D(matrix);
        cargoHome.Children.Add(cargo);
        cargo = null;
        cargoHome = null;
        OpenGripper();
    }
    public void StartPropellers(double rpm=1200) => SetPropellerSpeed(rpm);
    public void StopPropellers() => SetPropellerSpeed(0);
    public void SetPropellerSpeed(double rpm)
    {
        if(!double.IsFinite(rpm)||rpm<0) throw new ArgumentOutOfRangeException(nameof(rpm));
        PropellerRpm=rpm;
    }
    public void SetAttitude(double pitch,double roll,double heading)
    {
        var t=new Transform3DGroup();
        t.Children.Add(new TranslateTransform3D(0,-.65,0));
        t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1,0,0),pitch)));
        t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,0,1),roll)));
        t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0),heading)));
        t.Children.Add(new TranslateTransform3D(0,.65,0));
        body.Transform=t;
    }
    public void Update(double elapsedSeconds)
    {
        if(!double.IsFinite(elapsedSeconds)||elapsedSeconds<0) throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
        extension += Math.Clamp(extensionTarget-extension,-elapsedSeconds*1.5,elapsedSeconds*1.5);
        opening += Math.Clamp(openingTarget-opening,-elapsedSeconds*2,elapsedSeconds*2);
        gripper.Transform = new TranslateTransform3D(0,.38-.65*extension,0);
        leftJaw.Transform = new TranslateTransform3D(-(.17+.15*opening),0,0);
        rightJaw.Transform = new TranslateTransform3D(.17+.15*opening,0,0);
        cargoSocket.Transform = new TranslateTransform3D(0,-.25,0);
        phase=(phase+elapsedSeconds*PropellerRpm*6)%360;
        for(int i=0;i<4;i++)
        {
            var t=new Transform3DGroup();
            t.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0,1,0),(i==0||i==3?1:-1)*phase+i*37)));
            t.Children.Add(new TranslateTransform3D(centers[i].X,centers[i].Y,centers[i].Z));
            rotors[i].Transform=t;
        }
    }
}
