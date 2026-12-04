using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Views;
namespace CommunityDesigner.Services;
public static class CommunitySceneFraming
{
    public static void Frame(ModelWorldSharpDXUC world)
    {
        var viewport = world.Designer.Viewport;
        viewport.ModelUpDirection = new Vector3D(0, 0, 1);
        if (viewport.Camera is HelixToolkit.Wpf.SharpDX.ProjectionCamera camera)
        {
            camera.Position = new Point3D(0, 0, 1400);
            camera.LookDirection = new Vector3D(0, 0, -1400);
            camera.UpDirection = new Vector3D(0, 1, 0);
            camera.NearPlaneDistance = .05;
            camera.FarPlaneDistance = 100000;
        }
        var bounds = Rect3D.Empty;
        foreach (var model in world.Models.Items.Where(m => m.IsVisible))
        {
            bounds.Union(world.Models.GetControl(model.InstanceId).WorldBounds);
        }
        if (!bounds.IsEmpty && viewport.ActualWidth > 0 && viewport.ActualHeight > 0)
        {
            world.Designer.FitBounds(bounds);
        }
    }
}
