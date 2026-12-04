using System.Diagnostics;
using System.Windows.Threading;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
/// <summary>Runs existing native rig operations on the UI thread, retaining path-owned root transforms.</summary>
public sealed class WorldModelActions : IDisposable
{
    private readonly ModelInstanceControl target;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch elapsed = new();
    private readonly Dictionary<ControlAction, WorldModelActionTween> tweens = new();
    private double previousTime;
    private bool paused;
    private bool disposed;
    private double droneSettle;
    public bool? VisibilityOverride
    {
        get;
        private set;
    }
    public WorldModelActions(ModelInstanceControl target)
    {
        this.target = target;
        timer.Tick += Tick;
    }
    public void Execute(ControlAction action, double angle, double seconds)
    {
        WorldModelActionCatalog.Validate(target.Definition.ModelPath, new[] { new WorldPathKeyframe { Action = action, Angle = angle, Duration = seconds } });
        if (action is ControlAction.ShowObject or ControlAction.HideObject)
        {
            VisibilityOverride = action == ControlAction.ShowObject;
            target.Visibility = VisibilityOverride == true ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
            return;
        }
        if (target.Airliner is not null)
        {
            target.Airliner.Execute(action, angle, seconds);
            return;
        }
        var rolling = target.RollingRobot;
        var arm = target.RobotPose;
        var drone = target.Drone;
        switch (action)
        {
            case ControlAction.RobotStart:
                rolling!.Start();
                break;
            case ControlAction.RobotStop:
                rolling!.Stop();
                break;
            case ControlAction.RobotTurnHead:
                rolling.TurnHead(angle);
                Animate(action, rolling!.HeadAngle, angle, seconds, rolling.TurnHead);
                break;
            case ControlAction.RobotLeftArm:
                Animate(action, rolling!.LeftArmAngle, angle, seconds, rolling.SetLeftArm);
                break;
            case ControlAction.RobotRightArm:
                Animate(action, rolling!.RightArmAngle, angle, seconds, rolling.SetRightArm);
                break;
            case ControlAction.RobotBase:
                Animate(action, arm!.Base, angle, seconds, value => arm.Base = value);
                break;
            case ControlAction.RobotShoulder:
                Animate(action, arm!.Shoulder, angle, seconds, value => arm.Shoulder = value);
                break;
            case ControlAction.RobotElbow:
                Animate(action, arm!.Elbow, angle, seconds, value => arm.Elbow = value);
                break;
            case ControlAction.RobotWrist:
                Animate(action, arm!.Wrist, angle, seconds, value => arm.Wrist = value);
                break;
            case ControlAction.RobotOpenGrippers:
                rolling?.OpenGrippers();
                if (arm is not null)
                {
                    Animate(action, arm.Gripper, 1, seconds, value => arm.Gripper = value);
                }
                break;
            case ControlAction.RobotCloseGrippers:
                rolling?.CloseGrippers();
                if (arm is not null)
                {
                    Animate(action, arm.Gripper, 0, seconds, value => arm.Gripper = value);
                }
                break;
            case ControlAction.DroneStartPropellers:
                drone!.StartPropellers();
                StartTimer();
                break;
            case ControlAction.DroneStopPropellers:
                drone!.StopPropellers();
                break;
            case ControlAction.DroneExtendGripper:
                drone!.ExtendGripper();
                SettleDrone();
                break;
            case ControlAction.DroneRetractGripper:
                drone!.RetractGripper();
                SettleDrone();
                break;
            case ControlAction.DroneOpenGripper:
                drone!.OpenGripper();
                SettleDrone();
                break;
            case ControlAction.DroneCloseGripper:
                drone!.CloseGripper();
                SettleDrone();
                break;
        }
    }
    private void SettleDrone()
    {
        droneSettle = 2;
        StartTimer();
    }
    private void Animate(ControlAction action, double start, double end, double seconds, Action<double> apply)
    {
        if (action == ControlAction.RobotOpenGrippers)
        {
            action = ControlAction.RobotCloseGrippers;
        }
        tweens.Remove(action);
        if (seconds == 0)
        {
            apply(end);
            return;
        }
        tweens[action] = new WorldModelActionTween { Start = start, End = end, Duration = seconds, Apply = apply };
        StartTimer();
    }
    private void StartTimer()
    {
        if (disposed || paused || timer.IsEnabled)
        {
            return;
        }
        elapsed.Restart();
        previousTime = 0;
        timer.Start();
    }
    private void Tick(object? sender, EventArgs e)
    {
        double now = elapsed.Elapsed.TotalSeconds;
        double delta = Math.Max(0, now - previousTime);
        previousTime = now;
        foreach (var pair in tweens.ToArray())
        {
            var tween = pair.Value;
            tween.Elapsed += delta;
            double fraction = Math.Clamp(tween.Elapsed / tween.Duration, 0, 1);
            tween.Apply(tween.Start + (tween.End - tween.Start) * fraction);
            if (fraction >= 1)
            {
                tweens.Remove(pair.Key);
            }
        }
        target.Drone?.Update(delta);
        droneSettle = Math.Max(0, droneSettle - delta);
        if (tweens.Count == 0 && droneSettle == 0 && (target.Drone?.PropellerRpm ?? 0) == 0)
        {
            timer.Stop();
        }
    }
    public void Pause()
    {
        paused = true;
        timer.Stop();
        target.Airliner?.PauseAnimations();
    }
    public void Resume()
    {
        paused = false;
        target.Airliner?.ResumeAnimations();
        if (tweens.Count > 0 || droneSettle > 0 || (target.Drone?.PropellerRpm ?? 0) > 0)
        {
            StartTimer();
        }
    }
    public void Reset()
    {
        VisibilityOverride = null;
        target.Visibility = target.Definition.IsVisible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        timer.Stop();
        tweens.Clear();
        paused = false;
        droneSettle = 0;
        target.Airliner?.ResetActions();
        target.RollingRobot?.Stop();
        target.RollingRobot?.TurnHead(0);
        target.RollingRobot?.SetLeftArm(0);
        target.RollingRobot?.SetRightArm(0);
        target.RollingRobot?.CloseGrippers();
        target.RobotPose?.Reset();
        if (target.Drone is { } drone)
        {
            drone.StopPropellers();
            drone.RetractGripper();
            drone.OpenGripper();
            drone.Update(2);
        }
    }
    public void Dispose()
    {
        Reset();
        disposed = true;
        timer.Tick -= Tick;
    }
}
