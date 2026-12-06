using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Controls;
/// <summary>A native aircraft in the world's viewport; no camera or WPF control wrapper.</summary>
public sealed class AirlinerModel3D : GroupModel3D, IKeyframeAnimatable, IKeyframePlayback
{
        public List<string> GetActions()
    {
        return Enum.GetValues<ControlAction>().Where(action => action <= ControlAction.NoseDown).Select(action => action.ToString()).ToList();
    }
    public void ExecuteKeyframe(string json)
    {
        var commands = KeyframeCommands.Read(json);
        KeyframeCommands.Validate(this, commands);
        foreach (var command in commands)
        {
            Execute(Enum.Parse<ControlAction>(command.Action, true), command.Number("Angle", 0, -360, 360), command.Number("Duration", 0, 0, 3600));
        }
    }
    public void PauseKeyframes()
    {
        PauseAnimations();
    }
    public void ResumeKeyframes()
    {
        ResumeAnimations();
    }
    public void ResetKeyframes()
    {
        ResetActions();
    }
    public const string AssetReference = "builtin:airliner";
    private readonly AirlinerResources rig = new();
    private readonly Dictionary<AxisAngleRotation3D, AnimationClock> clocks = new();
    public bool LeftEngineRunning { get; private set; }
    public bool RightEngineRunning { get; private set; }
    public double GearAngle => rig.NoseGearRotation.Angle;
    public double FlapAngle => rig.LeftFlapRotation.Angle;
    public double RudderAngle => rig.RudderRotation.Angle;
    public double ElevatorAngle => rig.ElevatorRotation.Angle;
    public double Bank => bank.Angle;
    public double Pitch => -pitch.Angle;
    private readonly AxisAngleRotation3D bank = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D pitch = new(new Vector3D(0, 1, 0), 0);
    public AirlinerModel3D()
    {
        var attitude = new Transform3DGroup();
        attitude.Children.Add(new RotateTransform3D(bank));
        attitude.Children.Add(new RotateTransform3D(pitch));
        Transform = attitude;
        Children.Add((GroupModel3D)rig["AirlinerModel"]);
    }
    private void Execute(ControlAction action, double angle, double seconds)
    {
        if (!double.IsFinite(angle) || !double.IsFinite(seconds) || seconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds));
        }
        switch (action)
        {
            case ControlAction.StartEngine1:
                Spin(rig.LeftPropellerRotation, true);
                LeftEngineRunning = true;
                break;
            case ControlAction.StartEngine2:
                Spin(rig.RightPropellerRotation, true);
                RightEngineRunning = true;
                break;
            case ControlAction.StopEngine1:
                Spin(rig.LeftPropellerRotation, false);
                LeftEngineRunning = false;
                break;
            case ControlAction.StopEngine2:
                Spin(rig.RightPropellerRotation, false);
                RightEngineRunning = false;
                break;
            case ControlAction.GearUp:
            case ControlAction.GearDown:
                double gear = action == ControlAction.GearUp ? 90 : 0;
                Animate(rig.LeftMainGearRotation, gear, seconds);
                Animate(rig.RightMainGearRotation, -gear, seconds);
                Animate(rig.NoseGearRotation, gear, seconds);
                break;
            case ControlAction.FlapUp:
            case ControlAction.FlapHalf:
            case ControlAction.FlapDown:
                double flap = action == ControlAction.FlapUp ? 0 : action == ControlAction.FlapHalf ? 20 : 40;
                Animate(rig.LeftFlapRotation, flap, seconds);
                Animate(rig.RightFlapRotation, -flap, seconds);
                break;
            case ControlAction.SetRudder:
                Animate(rig.RudderRotation, angle, seconds);
                break;
            case ControlAction.SetElevator:
                Animate(rig.ElevatorRotation, angle, seconds);
                break;
            case ControlAction.BankLeft:
            case ControlAction.BankRight:
                Animate(bank, (action == ControlAction.BankLeft ? -1 : 1) * Math.Abs(angle), seconds);
                break;
            case ControlAction.NoseUp:
            case ControlAction.NoseDown:
                Animate(pitch, (action == ControlAction.NoseUp ? -1 : 1) * Math.Abs(angle), seconds);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(action));
        }
    }
    private void Animate(AxisAngleRotation3D rotation, double value, double seconds)
    {
        double current = rotation.Angle;
        rotation.ApplyAnimationClock(AxisAngleRotation3D.AngleProperty, null);
        if (clocks.Remove(rotation, out var oldClock))
        {
            oldClock.Controller?.Remove();
        }
        rotation.Angle = value;
        if (seconds > 0)
        {
            ApplyClock(rotation, new DoubleAnimation(current, value, TimeSpan.FromSeconds(seconds)));
        }
    }
    private void Spin(AxisAngleRotation3D rotation, bool running)
    {
        double current = rotation.Angle;
        rotation.ApplyAnimationClock(AxisAngleRotation3D.AngleProperty, null);
        if (clocks.Remove(rotation, out var oldClock))
        {
            oldClock.Controller?.Remove();
        }
        rotation.Angle = current;
        if (running)
        {
            ApplyClock(rotation, new DoubleAnimation(current, current + 360, TimeSpan.FromSeconds(0.15))
            {
                RepeatBehavior = RepeatBehavior.Forever
            });
        }
    }
    private void ApplyClock(AxisAngleRotation3D rotation, DoubleAnimation animation)
    {
        var clock = (AnimationClock)animation.CreateClock(true);
        clocks[rotation] = clock;
        rotation.ApplyAnimationClock(AxisAngleRotation3D.AngleProperty, clock);
        clock.Controller!.Begin();
    }
    public void PauseAnimations()
    {
        foreach (var clock in clocks.Values)
        {
            clock.Controller?.Pause();
        }
    }
    public void ResumeAnimations()
    {
        foreach (var clock in clocks.Values)
        {
            clock.Controller?.Resume();
        }
    }
    public void ResetActions()
    {
        foreach (ControlAction action in new[] { ControlAction.StopEngine1, ControlAction.StopEngine2, ControlAction.GearDown, ControlAction.FlapUp, ControlAction.SetRudder, ControlAction.SetElevator, ControlAction.BankLeft, ControlAction.NoseUp })
        {
            Execute(action, 0, 0);
        }
    }
}
