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
    public static IReadOnlyList<string> Actions(CatoriInterfaces.IKeyframeAnimatable? target)
    {
        return target?.GetActions() ?? new List<string>();
    }
    public static void Validate(CatoriInterfaces.IKeyframeAnimatable target, IEnumerable<WorldPathKeyframe> frames)
    {
        foreach (var frame in frames)
        {
            CatoriInterfaces.KeyframeCommands.Validate(target, CatoriInterfaces.KeyframeCommands.Read(frame.Json));
        }
    }
}
