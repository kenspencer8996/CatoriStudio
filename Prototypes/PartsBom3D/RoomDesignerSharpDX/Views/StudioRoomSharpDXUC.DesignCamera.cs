using ModelDesignerSharpDX.Services;
namespace RoomDesignerSharpDX.Views;
public partial class StudioRoomSharpDXUC
{
    public void RestoreDesignCamera()
    {
        var camera = SceneDesignCameraDocument.Read(SceneDefinitionJson);
        if (camera is not null)
        {
            ActionZones.Camera.Apply(camera);
            ActionZones.Camera.Reset();
        }
    }
}
