using CatoriInterfaces;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Controls.Geometry;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Media3D;
namespace ModelDesignerSharpDX.Controls;
public sealed class Robot3D : GroupModel3D, IKeyframeAnimatable, IKeyframePlayback
{
    public const string AssetReference = "builtin:robot";
    private RobotPoseSteps? steps;
    public const double BaseHeight = .55;
    public const double LowerLength = 2;
    public const double UpperLength = 1.6;
    private readonly RobotPose pose;
    private readonly AxisAngleRotation3D baseRotation = new(new Vector3D(0, 1, 0), 0);
    private readonly AxisAngleRotation3D shoulderRotation = new(new Vector3D(0, 0, 1), 0);
    private readonly AxisAngleRotation3D elbowRotation = new(new Vector3D(0, 0, 1), 0);
    private readonly AxisAngleRotation3D wristRotation = new(new Vector3D(0, 1, 0), 0);
    private readonly TranslateTransform3D leftFinger = new();
    private readonly TranslateTransform3D rightFinger = new();
    private readonly MeshGeometryModel3D leftFingerModel;
    private readonly MeshGeometryModel3D rightFingerModel;
    public GroupModel3D BaseJoint { get; }
    public GroupModel3D ShoulderJoint { get; }
    public GroupModel3D ElbowJoint { get; }
    public GroupModel3D WristJoint { get; }
    public double FingerGap => rightFinger.OffsetX - leftFinger.OffsetX - .14;
    public event Action<string>? PosePlaybackError;

    public Robot3D(RobotPose pose, bool includeFloor = false)
    {
        this.pose = pose;
        var floor = RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Box(7, .08, 7), Color.FromRgb(38, 63, 77));
        floor.Transform = new TranslateTransform3D(0, -.08, 0);
        if (includeFloor) Children.Add(floor);
        BaseJoint = Joint(baseRotation, 0);
        Children.Add(BaseJoint);
        BaseJoint.Children.Add(RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Cylinder(.65, BaseHeight), Color.FromRgb(73, 96, 112)));
        ShoulderJoint = Joint(shoulderRotation, BaseHeight);
        BaseJoint.Children.Add(ShoulderJoint);
        AddPivot(ShoulderJoint);
        ShoulderJoint.Children.Add(RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Box(.38, LowerLength, .38), Color.FromRgb(243, 164, 58)));
        ElbowJoint = Joint(elbowRotation, LowerLength);
        ShoulderJoint.Children.Add(ElbowJoint);
        AddPivot(ElbowJoint);
        ElbowJoint.Children.Add(RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Box(.30, UpperLength, .30), Color.FromRgb(255, 193, 82)));
        WristJoint = Joint(wristRotation, UpperLength);
        ElbowJoint.Children.Add(WristJoint);
        WristJoint.Children.Add(RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Cylinder(.25, .28), Color.FromRgb(93, 223, 205)));
        var palm = RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Box(.65, .17, .28), Color.FromRgb(77, 111, 126));
        palm.Transform = new TranslateTransform3D(0, .28, 0);
        WristJoint.Children.Add(palm);
        leftFingerModel = AddFinger(leftFinger);
        rightFingerModel = AddFinger(rightFinger);
        pose.PropertyChanged += (_, _) => Update();
        Update();
    }
    public Point3D WristPosition => ToWorld(new Point3D());
    public Point3D ToolPosition => ToWorld(new Point3D(0, .9, 0));
    public Point3D LeftFingerPosition => ToWorld(leftFinger.Transform(new Point3D()));
    public Point3D RightFingerPosition => ToWorld(rightFinger.Transform(new Point3D()));
    private Point3D ToWorld(Point3D point)
    {
        point = WristJoint.Transform.Transform(point);
        point = ElbowJoint.Transform.Transform(point);
        point = ShoulderJoint.Transform.Transform(point);
        point = BaseJoint.Transform.Transform(point);
        return Transform.Transform(point);
    }
    private MeshGeometryModel3D AddFinger(TranslateTransform3D translation)
    {
        var finger = RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Box(.14, .5, .22), Color.FromRgb(105, 230, 212));
        finger.Transform = translation;
        WristJoint.Children.Add(finger);
        return finger;
    }
    private static GroupModel3D Joint(AxisAngleRotation3D rotation, double offset)
    {
        return new GroupModel3D { Transform = JointTransform(rotation, offset) };
    }
    private static Transform3D JointTransform(AxisAngleRotation3D rotation, double offset)
    {
        var transforms = new Transform3DGroup();
        transforms.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(rotation.Axis, rotation.Angle)));
        transforms.Children.Add(new TranslateTransform3D(0, offset, 0));
        return transforms;
    }
    private static void AddPivot(GroupModel3D group)
    {
        var pivot = RobotPrimitiveMeshes.Model(RobotPrimitiveMeshes.Cylinder(.28, .58), Color.FromRgb(78, 119, 142));
        var transforms = new Transform3DGroup();
        transforms.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 90)));
        transforms.Children.Add(new TranslateTransform3D(0, 0, -.29));
        pivot.Transform = transforms;
        group.Children.Add(pivot);
    }
    private void Update()
    {
        baseRotation.Angle = pose.Base;
        shoulderRotation.Angle = pose.Shoulder;
        elbowRotation.Angle = pose.Elbow;
        wristRotation.Angle = pose.Wrist;
        double separation = .08 + .25 * pose.Gripper;
        leftFinger.OffsetX = -separation;
        rightFinger.OffsetX = separation;
        leftFinger.OffsetY = .43;
        rightFinger.OffsetY = .43;
        // Reassign transforms to notify the SharpDX scene graph.
        BaseJoint.Transform = JointTransform(baseRotation, 0);
        ShoulderJoint.Transform = JointTransform(shoulderRotation, BaseHeight);
        ElbowJoint.Transform = JointTransform(elbowRotation, LowerLength);
        WristJoint.Transform = JointTransform(wristRotation, UpperLength);
        leftFingerModel.Transform = new TranslateTransform3D(leftFinger.OffsetX, .43, 0);
        rightFingerModel.Transform = new TranslateTransform3D(rightFinger.OffsetX, .43, 0);
    }
    private readonly KeyframeTweenPlayer keyframeTweens = new();
    public List<string> GetActions()
    {
        return new() { "JsonFilePath(string)" };
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            switch (command.Action.ToLowerInvariant())
            {
 
                case "jsonfilepath":
                    PlayPoseFile(command.Json);

                    break;
            }
        }
    }
    private async Task RunRobotSteps()
    {
        foreach (var step in steps.Steps)
        {
            double angle = step.Angle;
            double seconds = step.Duration;

            switch (step.Action.ToLower())
            {
                case "base":
                    keyframeTweens.Animate("Base", pose.Base, angle, seconds, value => pose.Base = value);
                    break;
                case "shoulder":
                    keyframeTweens.Animate("Shoulder", pose.Shoulder, angle, seconds, value => pose.Shoulder = value);
                    break;
                case "elbow":
                    keyframeTweens.Animate("Elbow", pose.Elbow, angle, seconds, value => pose.Elbow = value);
                    break;
                case "wrist":
                    keyframeTweens.Animate("Wrist", pose.Wrist, angle, seconds, value => pose.Wrist = value);
                    break;
                case "opengrippers":
                    keyframeTweens.Animate("Gripper", pose.Gripper, 1, seconds, value => pose.Gripper = value);
                    break;
                case "closegrippers":
                    keyframeTweens.Animate("Gripper", pose.Gripper, 0, seconds, value => pose.Gripper = value);
                    break;
                case "setgripper":
                    keyframeTweens.Animate(
                        "Gripper",
                        pose.Gripper,
                        Math.Clamp(angle / 100.0, 0, 1),
                        seconds,
                        value => pose.Gripper = value);
                    break;
                    case "pause":
                    await Task.Delay(TimeSpan.FromSeconds(seconds));
                    break;
                default:
                    break;
            }
        }       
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
        pose.Reset();
    }
    private void PlayPoseFile(string commandJson)
    {
        string? fileName = null;
        string? filePath = null;

        try
        {
            using var command = JsonDocument.Parse(commandJson);
            var root = command.RootElement;

            // Accept the named field or a mapper that writes a flat Value field.
            if (!root.TryGetProperty("JsonFilePath", out var value))
                root.TryGetProperty("Value", out value);

            fileName = value.ValueKind == JsonValueKind.String
                ? value.GetString()?.Trim()
                : null;

            if (string.IsNullOrWhiteSpace(fileName) ||
                fileName is "." or ".." ||
                fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new InvalidDataException("Enter a pose filename, not a path.");
            }

            if (!fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                fileName += ".json";

            var studioPath = Path.Combine(@"C:\StudioData\Definitions\Robot", fileName);
            var gamePath = Path.Combine(@"C:\CatoriData\Definitions\Robot", fileName);

            filePath = File.Exists(studioPath) ? studioPath : gamePath;
            using var poseFile = JsonDocument.Parse(File.ReadAllText(filePath));
            string jsonText = File.ReadAllText(filePath);
            steps = GenericJsonSerializer.Deserialize<RobotPoseSteps>(jsonText);

            RunRobotSteps();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
            JsonException or ArgumentException or InvalidOperationException or InvalidDataException)
        {
            var message = $"Robot pose '{filePath ?? fileName ?? "(no filename)"}': {ex.Message}";
            Trace.TraceError(message);
            PosePlaybackError?.Invoke(message);
        }
    }
}
