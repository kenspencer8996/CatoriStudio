using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class WorldTravelControlEligibility
{
    private static readonly HashSet<string> travelAssets = new(StringComparer.OrdinalIgnoreCase)
    {
        SceneComponentControl.SimpleCarAssetReference,
        DeliveryTruck3D.AssetReference,
        Forklift3D.AssetReference,
        RollingRobot3D.AssetReference,
        DeliveryDrone3D.AssetReference,
        AirlinerModel3D.AssetReference
    };

    public static bool CanTravel(WorldModelInstance model)
    {
        return travelAssets.Contains(model.ModelPath);
    }
}
