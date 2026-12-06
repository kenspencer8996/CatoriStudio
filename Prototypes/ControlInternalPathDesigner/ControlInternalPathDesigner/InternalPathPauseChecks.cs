using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;
namespace ControlInternalPathDesigner;
public static class InternalPathPauseChecks
{
    public static void Run(Action<bool, string> check)
    {
        using var conveyor = new ConveyorWithRollers();
        Verify(conveyor, conveyor, "Start", "Stop", () => conveyor.IsRunning, check);
        var robot = new RollingRobot3D();
        try
        {
            Verify(robot, robot, "RobotStart", "RobotStop", () => robot.IsRunning, check);
        }
        finally
        {
            robot.ResetKeyframes();
            robot.Dispose();
        }
    }
    private static void Verify(IKeyframeAnimatable control, IKeyframePlayback playback, string start, string stop, Func<bool> running, Action<bool, string> check)
    {
        control.ExecuteKeyframe(start);
        playback.PauseKeyframes();
        playback.PauseKeyframes();
        playback.ResumeKeyframes();
        check(running(), start + ": repeated pauses preserve the intended running state");
        playback.PauseKeyframes();
        control.ExecuteKeyframe(stop);
        playback.ResumeKeyframes();
        check(!running(), stop + ": a stop keyframe during a pause prevents later resumption");
        playback.PauseKeyframes();
        control.ExecuteKeyframe(start);
        playback.PauseKeyframes();
        check(!running(), start + ": time-stepped start actions stay frozen while paused");
        playback.ResumeKeyframes();
        check(running(), start + ": the intended start action resumes with the sequence");
        playback.ResetKeyframes();
    }
}
