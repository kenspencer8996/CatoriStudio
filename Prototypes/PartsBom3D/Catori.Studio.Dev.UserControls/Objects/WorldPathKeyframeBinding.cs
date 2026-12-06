using ModelDesignerSharpDX.Views;
namespace Catori.Studio.Dev.UserControls.Objects;
/// <summary>Connect native targets to the existing path crossing runner without a visual wrapper.</summary>
public static class WorldPathKeyframeBinding
{
    public static void Configure(ModelWorldSharpDXUC world)
    {
        RoomDesignerSharpDX.Services.SceneWorldPathBinding.Configure(world);
    }
}

