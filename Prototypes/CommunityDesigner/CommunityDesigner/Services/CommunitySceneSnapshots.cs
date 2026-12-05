using CommunityDesigner.Models;
using CommunityDesigner.Views;
namespace CommunityDesigner.Services;
public static class CommunitySceneSnapshots
{
    public static CommunitySceneSnapshot Capture(CommunityDesignerWindow view)
    {
        return new CommunitySceneSnapshot(view.Controller.Files.Capture(), view.CommunitySurface.Models.Items.ToDictionary(m => m.InstanceId, m => new CommunityModelGeometry(view.CommunitySurface.Models.GetControl(m.InstanceId).Transform.Value, view.CommunitySurface.Models.GetControl(m.InstanceId).WorldBounds)));
    }
}
