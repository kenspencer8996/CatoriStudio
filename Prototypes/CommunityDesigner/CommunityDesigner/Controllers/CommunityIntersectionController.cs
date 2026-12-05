using System.Windows.Media.Media3D;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Models;
namespace CommunityDesigner.Controllers;
public sealed class CommunityIntersectionController
{
    private readonly CommunityDesignerWindow view;
    public CommunityIntersectionController(CommunityDesignerWindow view)
    {
        this.view = view;
    }
    public WorldModelInstance? TryInsert(StreetBlockDefinition template, Point3D click)
    {
        var source = CommunitySceneSnapshots.Capture(view);
        var hit = CommunityStreetHitTest.Find(source, click);
        if (hit is null)
        {
            return null;
        }
        var junction = CommunityInsertedJunction.Build(source, hit, template, click);
        string document = CommunityIntersectionInsertion.Insert(source, hit, junction);
        view.Controller.Files.Restore(document);
        var instance = view.CommunitySurface.Models.Items.Single(m => m.InstanceId == junction.InstanceId);
        view.CommunitySurface.Models.Select(instance);
        view.CommunityStatus.Text = "Street split, junction aligned and both segments connected. Vehicle and pedestrian routes updated; authored full-length paths/keyframes retained as independent routes.";
        return instance;
    }
}
