using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;
using HelixToolkit.Geometry;
using HelixToolkit.Maths;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using System.Diagnostics;
using System.Numerics;
using System.Windows.Media;
using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Controls
{
    public class ConveyorWithRollers : GroupModel3D, ModelDesignerSharpDX.Services.IWorldPathProvider, IKeyframeAnimatable, IKeyframePlayback
    {
        public IReadOnlyList<Point3D> Centerline => new[]
        {
            new Point3D(-Length / 2, 0, Height + .9),
            new Point3D(Length / 2, 0, Height + .9)
        };
            private bool resumeKeyframeRollers;
    private bool keyframesPaused;
    public List<string> GetActions()
    {
        return new() { "Start", "Stop", "SetSpeed", "Reverse" };
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            switch (command.Action.ToLowerInvariant())
            {
                case "start":
                    if (keyframesPaused)
                    {
                        resumeKeyframeRollers = true;
                    }
                    else
                    {
                        Start();
                    }
                    break;
                case "stop":
                    resumeKeyframeRollers = false;
                    Stop();
                    break;
                case "setspeed":
                    SetSpeed(command.Number("Speed", Speed, 0, 1000000));
                    break;
                case "reverse":
                    Reverse();
                    break;
            }
        }
    }
    public void PauseKeyframes()
    {
        if (!keyframesPaused)
        {
            resumeKeyframeRollers = IsRunning;
            keyframesPaused = true;
            Stop();
        }
    }
    public void ResumeKeyframes()
    {
        if (!keyframesPaused)
        {
            return;
        }
        keyframesPaused = false;
        if (resumeKeyframeRollers)
        {
            Start();
        }
    }
    public void ResetKeyframes()
    {
        keyframesPaused = false;
        resumeKeyframeRollers = false;
        Stop();
    }
    public const string AssetReference = "builtin:conveyor";

        private readonly List<AxisAngleRotation3D> rotations = new();
        private readonly Stopwatch clock = new();
        private double lastTime;
        private double angle;
        private int direction = 1;

        public double Length { get; }
        public double Width { get; }
        public double Height { get; }
        public double RollerDiameter { get; }
        public double RollerSpacing { get; }
        public double Speed { get; private set; }
        public Color4 FrameColor { get; }
        public bool IsRunning { get; private set; }
        public int RollerCount => rotations.Count;
        public Rect3D LocalBounds
        {
            get;
        }

        public ConveyorWithRollers() : this(600, 100, 80, 10, 15, 40) { }

        public ConveyorWithRollers(double length, double width, double height,
            double rollerDiameter = 10, double rollerSpacing = 15,
            double speed = 40, Color4? frameColor = null)
        {
            if (!Positive(length) || !Positive(width) || !Positive(height) ||
                !Positive(rollerDiameter) || !Positive(rollerSpacing) ||
                length < rollerDiameter || height <= rollerDiameter ||
                rollerSpacing < rollerDiameter || length / rollerSpacing > 5000 ||
                !double.IsFinite(speed) || speed < 0)
                throw new ArgumentOutOfRangeException(nameof(length), "Invalid conveyor dimensions or speed.");
            Length = length;
            Width = width;
            Height = height;
            RollerDiameter = rollerDiameter;
            RollerSpacing = rollerSpacing;
            Speed = speed;
            FrameColor = frameColor ?? new Color4(0.95f, 0.65f, 0.05f, 1f);
            Build();
            LocalBounds = Measure(this);
        }

        private static Rect3D Measure(Element3D element)
        {
            var bounds = Rect3D.Empty;
            if (element is MeshGeometryModel3D mesh && mesh.Geometry?.Positions is { } positions)
            {
                foreach (var position in positions)
                {
                    bounds.Union(new Point3D(position.X, position.Y, position.Z));
                }
            }
            if (element is GroupModel3D group)
            {
                foreach (var child in group.Children)
                {
                    bounds.Union(Measure(child));
                }
            }
            return bounds.IsEmpty ? bounds : element.Transform.TransformBounds(bounds);
        }
        private static bool Positive(double x) => double.IsFinite(x) && x > 0;
        private static PhongMaterial Material(Color4 color) => new PhongMaterial { DiffuseColor = color };
        private void Build()
        {
            var frame = Material(FrameColor);
            var steel = Material(new Color4(.25f, .28f, .31f, 1));
            var roller = Material(new Color4(.12f, .14f, .17f, 1));
            var stripe = Material(new Color4(.65f, .68f, .70f, 1));
            double r = RollerDiameter / 2;
            double rail = Math.Max(2, r * .7);
            double z = Height - r;
            var fixedMesh = new MeshBuilder();
            var legs = new MeshBuilder();
            foreach (int side in new[] { -1, 1 })
            {
                double y = side * (Width / 2 + rail / 2);
                fixedMesh.AddBox(V(0, y, z - r * .3), (float)Length, (float)rail, (float)(r * 2.6));
                int count = Math.Max(2, (int)Math.Ceiling(Length / (Width * 2)) + 1);
                for (int i = 0; i < count; i++)
                {
                    double x = -Length / 2 + rail + (Length - 2 * rail) * i / (count - 1);
                    double h = z - r;
                    legs.AddBox(V(x, y, h / 2), (float)rail, (float)rail, (float)h);
                    legs.AddBox(V(x, y, rail * .2), (float)(rail * 2), (float)(rail * 2), (float)(rail * .4));
                }
            }
            Children.Add(new MeshGeometryModel3D { Geometry = fixedMesh.ToMeshGeometry3D(), Material = frame });
            Children.Add(new MeshGeometryModel3D { Geometry = legs.ToMeshGeometry3D(), Material = steel });
            // Shared geometry; individual transforms. Stripe makes rotation visible.
            var cylinder = new MeshBuilder();
            cylinder.AddCylinder(V(0, -Width / 2, 0), V(0, Width / 2, 0), (float)RollerDiameter, 24);
            var cylinderGeometry = cylinder.ToMeshGeometry3D();
            var marker = new MeshBuilder();
            marker.AddBox(V(0, 0, r), (float)(r * .25), (float)(Width * .96), (float)(r * .08));
            var markerGeometry = marker.ToMeshGeometry3D();
            int n = 1 + (int)Math.Floor((Length - RollerDiameter) / RollerSpacing);
            for (int i = 0; i < n; i++)
            {
                double x = (i - (n - 1) / 2.0) * RollerSpacing;
                var rotation = new AxisAngleRotation3D(new Vector3D(0, 1, 0), 0);
                rotations.Add(rotation);
                var transform = new Transform3DGroup();
                transform.Children.Add(new RotateTransform3D(rotation));
                transform.Children.Add(new TranslateTransform3D(x, 0, z));
                var group = new GroupModel3D { Transform = transform };
                group.Children.Add(new MeshGeometryModel3D { Geometry = cylinderGeometry, Material = roller });
                group.Children.Add(new MeshGeometryModel3D { Geometry = markerGeometry, Material = stripe });
                Children.Add(group);
            }
        }
        private static Vector3 V(double x, double y, double z)
       => new Vector3((float)x, (float)y, (float)z);
        public void Start()
        {
            if (IsRunning) return;
            IsRunning = true;
            lastTime = 0;
            clock.Restart();
            CompositionTarget.Rendering += OnRendering;
        }
        public void Stop()
        {
            if (!IsRunning) return;
            CompositionTarget.Rendering -= OnRendering;
            clock.Stop();
            IsRunning = false;
        }
        public void SetSpeed(double speed)
        {
            if (!double.IsFinite(speed) || speed < 0) throw new ArgumentOutOfRangeException(nameof(speed));
            Speed = speed;
        }
        public void Reverse() => direction = -direction;
        private void OnRendering(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            double elapsed = now - lastTime;
            lastTime = now;
            angle = (angle + direction * Speed / (RollerDiameter / 2) * elapsed * 180 / Math.PI) % 360;
            foreach (var rotation in rotations) rotation.Angle = angle;
        }
        // IMPORTANT: call Stop before removing this control from a viewport.

    }
}
