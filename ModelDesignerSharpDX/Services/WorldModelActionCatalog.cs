using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Controls.Kiosk;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldModelActionCatalog
{
    public static bool IsNativeAsset(string path)
    {
        return new[] { AssemblyMachine3D.AssetReference, PaintMachine3D.AssetReference, SceneComponentControl.SimpleCarAssetReference, AirlinerModel3D.AssetReference, RollingRobot3D.AssetReference, Robot3D.AssetReference, DeliveryDrone3D.AssetReference, ConveyorWithRollers.AssetReference, WorkTable3D.AssetReference, Kiosk3D.AssetReference, Forklift3D.AssetReference }.Contains(path);
    }
    public static IReadOnlyList<string> Actions(CatoriInterfaces.IKeyframeAnimatable? target)
    {
        return target is null ? Array.Empty<string>() : target.GetActions().Append(WorldPathStartAction.Name).Distinct().ToArray();
    }
    public static void Validate(CatoriInterfaces.IKeyframeAnimatable target, IEnumerable<WorldPathKeyframe> frames)
    {
        foreach (var frame in frames)
        {
            if (frame.Action == WorldPathStartAction.Name)
            {
                _ = WorldPathStartAction.Parameters(frame.StartPathId);
                continue;
            }
            CatoriInterfaces.KeyframeCommands.Validate(target, CatoriInterfaces.KeyframeCommands.Read(frame.Json));
        }
    }
}
