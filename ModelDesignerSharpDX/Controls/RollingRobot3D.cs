using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Windows.Media.Media3D;
using HelixToolkit.Geometry;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;

// HelixToolkit 3.1.2. Local X forward, Y lateral, Z up.
// Construct and update on the WPF UI thread. Path engine owns root Transform.
public class RollingRobot3D : GroupModel3D, IKeyframeAnimatable, IKeyframePlayback, IPathMotionObserver
{
        public void BeginPathMotion()
    {
        Start();
    }
    public void AdvancePathMotion(double distance)
    {
        Advance(distance);
    }
    private readonly KeyframeTweenPlayer keyframeTweens = new();
    private bool resumeKeyframeWheels;
    private bool keyframesPaused;
    public List<string> GetActions()
    {
        return new() { "RobotStart", "RobotStop", "RobotTurnHead", "RobotLeftArm", "RobotRightArm", "RobotOpenGrippers", "RobotCloseGrippers" };
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            double angle = command.Number("Angle", 0, -360, 360);
            double seconds = command.Number("Duration", 0, 0, 3600);
            switch (command.Action.ToLowerInvariant())
            {
                case "robotstart":
                    if (keyframesPaused)
                    {
                        resumeKeyframeWheels = true;
                    }
                    else
                    {
                        Start();
                    }
                    break;
                case "robotstop":
                    resumeKeyframeWheels = false;
                    Stop();
                    break;
                case "robotturnhead":
                    keyframeTweens.Animate("Head", HeadAngle, angle, seconds, TurnHead);
                    break;
                case "robotleftarm":
                    keyframeTweens.Animate("LeftArm", LeftArmAngle, angle, seconds, SetLeftArm);
                    break;
                case "robotrightarm":
                    keyframeTweens.Animate("RightArm", RightArmAngle, angle, seconds, SetRightArm);
                    break;
                case "robotopengrippers":
                    OpenGrippers();
                    break;
                case "robotclosegrippers":
                    CloseGrippers();
                    break;
            }
        }
    }
    public void PauseKeyframes()
    {
        if (!keyframesPaused)
        {
            resumeKeyframeWheels = IsRunning;
            keyframesPaused = true;
            Stop();
        }
        keyframeTweens.Pause();
    }
    public void ResumeKeyframes()
    {
        if (!keyframesPaused)
        {
            return;
        }
        keyframesPaused = false;
        if (resumeKeyframeWheels)
        {
            Start();
        }
        keyframeTweens.Resume();
    }
    public void ResetKeyframes()
    {
        keyframesPaused = false;
        keyframeTweens.Reset();
        resumeKeyframeWheels = false;
        Stop();
        TurnHead(0);
        SetLeftArm(0);
        SetRightArm(0);
        CloseGrippers();
    }
    public const string AssetReference = "builtin:rolling_robot";

    public enum RobotStyle { Industrial, Helper, Delivery }
    private readonly List<(AxisAngleRotation3D Rotation, double Radius)> wheels = new();
    private readonly List<(TranslateTransform3D Translation, double X, double Z)> treads = new();
    private AxisAngleRotation3D headYaw = new();
    private AxisAngleRotation3D leftArm = new(), rightArm = new();
    private AxisAngleRotation3D leftGrip = new(), rightGrip = new();
    private RobotStyle appearance;
    private double treadTravel;
    private bool built;
    private double trackLength;
    private readonly PhongMaterial blue = Mat(.12f, .48f, .82f), dark = Mat(.075f, .09f, .13f),
        steel = Mat(.55f, .62f, .67f), eye = Mat(1f, .69f, .15f),
        cream = Mat(.91f, .85f, .71f), purple = Mat(.24f, .16f, .34f), cargo = Mat(.85f, .47f, .12f);

    public RobotStyle Appearance { get => appearance; set => SetAppearance(value); }
    public bool IsRunning { get; private set; }
    public double HeadAngle => headYaw.Angle;
    public double LeftArmAngle => leftArm.Angle;
    public double RightArmAngle => rightArm.Angle;
    public double Size { get; }
    public RollingRobot3D() : this(RobotStyle.Helper) { }
    public RollingRobot3D(RobotStyle style, double size = 1)
    {
        if (!double.IsFinite(size) || size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        Size = size;
        SetAppearance(style);
    }
    public void SetAppearance(RobotStyle style)
    {
        if (!Enum.IsDefined(typeof(RobotStyle), style)) throw new ArgumentOutOfRangeException(nameof(style));
        if (built && appearance == style) return;
        Stop();
        foreach (var child in new List<Element3D>(Children)) { Children.Remove(child); child.Dispose(); }
        wheels.Clear(); treads.Clear(); treadTravel = 0;
        appearance = style;
        var root = new GroupModel3D { Transform = new ScaleTransform3D(Size, Size, Size) };
        Children.Add(root);
        Build(root, style);
        built = true;
    }
    private static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);
    private static PhongMaterial Mat(float r, float g, float b) => new() { DiffuseColor = new Color4(r, g, b, 1) };
    private static void Add(GroupModel3D p, MeshBuilder b, PhongMaterial m) => p.Children.Add(new MeshGeometryModel3D { Geometry = b.ToMesh().ToMeshGeometry3D(), Material = m });
    private static void Box(GroupModel3D p, PhongMaterial m, double x, double y, double z, double l, double w, double h)
    { var b = new MeshBuilder(); b.AddBox(V(x, y, z), (float)l, (float)w, (float)h); Add(p, b, m); }
    private static void Cylinder(GroupModel3D p, PhongMaterial m, Vector3 a, Vector3 b, double diameter)
    { var mesh = new MeshBuilder(); mesh.AddCylinder(a, b, (float)diameter, 24); Add(p, mesh, m); }
    private static void Ball(GroupModel3D p, PhongMaterial m, double x, double y, double z, double r)
    { var b = new MeshBuilder(); b.AddSphere(V(x, y, z), (float)r, 20, 12); Add(p, b, m); }
    private static GroupModel3D Pivot(GroupModel3D p, double x, double y, double z, Vector3D axis, out AxisAngleRotation3D rot)
    {
        rot = new AxisAngleRotation3D(axis, 0);
        var t = new Transform3DGroup(); t.Children.Add(new RotateTransform3D(rot)); t.Children.Add(new TranslateTransform3D(x, y, z));
        var g = new GroupModel3D { Transform = t }; p.Children.Add(g); return g;
    }
    private void Wheel(GroupModel3D p, double x, double y, double r, double width)
    {
        var g = Pivot(p, x, y, r, new Vector3D(0, 1, 0), out var rot); wheels.Add((rot, r));
        Cylinder(g, dark, V(0, -width / 2, 0), V(0, width / 2, 0), r * 2);
        Cylinder(g, steel, V(0, -width * .54, 0), V(0, width * .54, 0), r * 1.25);
        Box(g, dark, r * .28, 0, 0, r * .18, width * 1.12, r * .38);
    }
    private void Track(GroupModel3D p, double y)
    {
        const double r = .18, half = .36, width = .19;
        trackLength = 4 * half + 2 * Math.PI * r;
        Box(p, dark, 0, y, r, 2 * half, width, .29);
        foreach (double x in new[] { -half, 0, half }) Wheel(p, x, y, r, width * .86);
        for (int i = 0; i < 30; i++)
        {
            var tr = new TranslateTransform3D();
            var g = new GroupModel3D { Transform = tr }; p.Children.Add(g);
            Box(g, dark, 0, 0, 0, .10, width * 1.10, .045);
            Box(g, steel, 0, 0, .02, .025, width * 1.1, .012);
            treads.Add((tr, i * trackLength / 30, y));
        }
    }
    private void UpdateTreads()
    {
        foreach (var t in treads)
        {
            const double h = .36, r = .18;
            double s = ((t.X + treadTravel) % trackLength + trackLength) % trackLength;
            double x, z;
            if (s < 2 * h) { x = -h + s; z = 2 * r; }
            else if ((s -= 2 * h) < Math.PI * r) { double a = s / r; x = h + r * Math.Sin(a); z = r + r * Math.Cos(a); }
            else if ((s -= Math.PI * r) < 2 * h) { x = h - s; z = 0; }
            else { s -= 2 * h; double a = s / r; x = -h - r * Math.Sin(a); z = r - r * Math.Cos(a); }
            t.Translation.OffsetX = x; t.Translation.OffsetY = t.Z; t.Translation.OffsetZ = z + .025;
        }
    }
    private void Build(GroupModel3D p, RobotStyle style)
    {
        if (style == RobotStyle.Delivery)
        {
            foreach (int side in new[] { -1, 1 }) foreach (double x in new[] { -.45, 0, .45 }) Wheel(p, x, side * .39, .22, .20);
            Box(p, purple, 0, 0, .34, 1.22, .72, .24);
            Box(p, cream, 0, 0, .66, 1.22, .72, .48);
            Box(p, purple, 0, 0, .93, 1.30, .80, .08);
            Box(p, purple, .62, 0, .69, .045, .57, .27);
            foreach (int side in new[] { -1, 1 }) Ball(p, eye, .65, side * .16, .69, .055);
            Cylinder(p, steel, V(-.45, .25, .97), V(-.45, .25, 1.35), .025);
            Box(p, eye, -.35, .25, 1.31, .20, .035, .12);
            Box(p, cargo, -.12, 0, 1.16, .60, .50, .40);
            Box(p, cream, -.12, 0, 1.365, .065, .50, .012);
            return;
        }
        Track(p, -.40); Track(p, .40); UpdateTreads();
        bool tall = style == RobotStyle.Industrial;
        Box(p, blue, 0, 0, .40, .95, .66, .20);
        double shoulder = tall ? 1.38 : .92;
        if (tall) Cylinder(p, blue, V(0, 0, .47), V(0, 0, 1.50), .49);
        else Box(p, blue, 0, 0, .75, .60, .65, .54);
        Box(p, steel, .26, 0, tall ? 1.19 : .76, .055, .30, .21);
        foreach (int side in new[] { -1, 1 })
        {
            var arm = Pivot(p, 0, side * .34, shoulder, new Vector3D(0, 1, 0), out var rotation);
            if (side < 0) leftArm = rotation; else rightArm = rotation;
            Ball(arm, steel, 0, 0, 0, .14);
            Cylinder(arm, blue, V(0, 0, 0), V(.16, side * .22, -.19), .15);
            Ball(arm, steel, .16, side * .22, -.19, .10);
            Cylinder(arm, steel, V(.16, side * .22, -.19), V(.40, side * .22, -.25), .12);
            var grip = Pivot(arm, .40, side * .22, -.25, new Vector3D(0, 0, 1), out var gr);
            if (side < 0) leftGrip = gr; else rightGrip = gr;
            Box(grip, steel, .05, -.09, 0, .23, .07, .10);
            Box(arm, steel, .45, side * .22 + .09, -.25, .23, .07, .10);
        }
        double headZ = tall ? 1.79 : 1.22;
        Cylinder(p, steel, V(0, 0, shoulder + .1), V(0, 0, headZ), .17);
        var head = Pivot(p, 0, 0, headZ, new Vector3D(0, 0, 1), out headYaw);
        Box(head, blue, 0, 0, 0, .39, .64, .36);
        foreach (int side in new[] { -1, 1 })
        {
            Cylinder(head, steel, V(.18, side * .16, 0), V(.26, side * .16, 0), .25);
            Cylinder(head, dark, V(.26, side * .16, 0), V(.29, side * .16, 0), .19);
            Ball(head, eye, .30, side * .16, 0, .078);
        }
        Cylinder(head, steel, V(0, 0, .18), V(0, 0, .36), .035);
        Ball(head, eye, 0, 0, .38, .055);
    }
    public void Start() => IsRunning = true;
    public void Stop() => IsRunning = false;
    // Call from path player with signed distance travelled since previous update, in world units.
    // Assumes Size is the only scale applied; compensate externally for additional root scaling.
    public void Advance(double distance)
    {
        if (!IsRunning || !double.IsFinite(distance)) return;
        double d = distance / Size;
        foreach (var w in wheels) w.Rotation.Angle = (w.Rotation.Angle + d / w.Radius * 180 / Math.PI) % 360;
        if (treads.Count > 0) { treadTravel = (treadTravel + d) % trackLength; UpdateTreads(); }
    }
    public void TurnHead(double angle)
    {
        if (appearance != RobotStyle.Delivery)
            headYaw.Angle = angle;
    }
    public void SetLeftArm(double angle)
    {
        if (appearance != RobotStyle.Delivery)
            leftArm.Angle = angle;
    }
    public void SetRightArm(double angle)
    {
        if (appearance != RobotStyle.Delivery)
            rightArm.Angle = angle;
    }
    public void OpenGrippers()
    {
        if (appearance != RobotStyle.Delivery)
        {
            leftGrip.Angle = -35;
            rightGrip.Angle = -35;
        }
    }
    public void CloseGrippers()
    {
        if (appearance != RobotStyle.Delivery)
        {
            leftGrip.Angle = 0;
            rightGrip.Angle = 0;
        }
    }
}
