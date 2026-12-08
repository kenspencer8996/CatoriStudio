using RoomDesignerSharpDX.Views;
namespace RoomDesignerSharpDX.Controllers;
public sealed class BuildingSceneController : IDisposable
{
    private readonly BuildingSceneSharpDXUC view;
    public BuildingSceneController(BuildingSceneSharpDXUC view)
    {
        this.view = view;
    }
    public void Dispose()
    {
        view.BuildingSceneBackground.Dispose();
    }
}
