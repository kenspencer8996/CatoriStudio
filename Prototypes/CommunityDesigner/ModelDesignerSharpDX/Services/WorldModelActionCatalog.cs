using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Controls.Kiosk;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldModelActionCatalog
{
    public static bool IsNativeAsset(string path)
    {
        return new[] { AssemblyMachine3D.AssetReference, PaintMachine3D.AssetReference, SceneComponentControl.SimpleCarAssetReference, AirlinerModel3D.AssetReference, RollingRobot3D.AssetReference, Robot3D.AssetReference, DeliveryDrone3D.AssetReference, ConveyorWithRollers.AssetReference, WorkTable3D.AssetReference, Kiosk3D.AssetReference }.Contains(path);
    }
    public static IReadOnlyList<ControlAction> Actions(string? path)
    {
        return SpecificActions(path).Concat(new[] { ControlAction.ShowObject, ControlAction.HideObject }).Distinct().ToArray();
    }
    private static IReadOnlyList<ControlAction> SpecificActions(string? path)
    {
        if (path == AirlinerModel3D.AssetReference)
        {
            return Enum.GetValues<ControlAction>().Where(action => action <= ControlAction.NoseDown).ToArray();
        }
        if (path == RollingRobot3D.AssetReference)
        {
            return new[] { ControlAction.RobotStart, ControlAction.RobotStop, ControlAction.RobotTurnHead, ControlAction.RobotLeftArm, ControlAction.RobotRightArm, ControlAction.RobotOpenGrippers, ControlAction.RobotCloseGrippers };
        }
        if (path == Robot3D.AssetReference)
        {
            return new[] { ControlAction.RobotBase, ControlAction.RobotShoulder, ControlAction.RobotElbow, ControlAction.RobotWrist, ControlAction.RobotOpenGrippers, ControlAction.RobotCloseGrippers };
        }
        if (path == DeliveryDrone3D.AssetReference)
        {
            return Enum.GetValues<ControlAction>().Where(action => action >= ControlAction.DroneStartPropellers && action <= ControlAction.DroneCloseGripper).ToArray();
        }
        return Array.Empty<ControlAction>();
    }
    public static void Validate(string path, IEnumerable<WorldPathKeyframe> frames)
    {
        var allowed = Actions(path);
        foreach (var frame in frames)
        {
            if (!allowed.Contains(frame.Action))
            {
                throw new InvalidOperationException("Keyframe action " + frame.Action + " is not supported by this path's target model.");
            }
        }
    }
}
