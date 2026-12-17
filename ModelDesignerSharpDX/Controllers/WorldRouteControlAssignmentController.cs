using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldRouteControlAssignmentController
{
    private readonly WorldPathRouteDesignerWindow view;
    private readonly ModelWorldSharpDXUC world;
    private readonly WorldPathRouteDesignerController routes;

    public WorldRouteControlAssignmentController(WorldPathRouteDesignerWindow view, ModelWorldSharpDXUC world, WorldPathRouteDesignerController routes)
    {
        this.view = view;
        this.world = world;
        this.routes = routes;
        view.SceneControlSelector.ItemsSource = new System.Windows.Data.ListCollectionView(world.Models.Items)
        {
            Filter = item => item is WorldModelInstance model && WorldTravelControlEligibility.CanTravel(model)
        };
    }

    public IEnumerable<WorldModelInstance> SceneControls => view.SceneControlSelector.ItemsSource.Cast<WorldModelInstance>();
    public WorldModelInstance? SelectedControl => view.SceneControlSelector.SelectedItem as WorldModelInstance;

    public void Select(Guid id)
    {
        view.SceneControlSelector.SelectedItem = SceneControls.FirstOrDefault(model => model.InstanceId == id);
        SelectionChanged();
    }

    public void SelectionChanged()
    {
        if (view.SceneControlSelector.SelectedItem is WorldModelInstance model)
        {
            world.Models.Select(model);
        }
        routes.Draw();
    }

    public void Refresh()
    {
        var path = routes.SelectedPath;
        var target = world.Models.Items.FirstOrDefault(model => model.InstanceId == path?.TargetInstanceId);
        view.ControlAssignmentLabel.Text = path is null ? "Select a path on the map."
            : "Selected path: " + path.Name + "\nAssigned control: " + (target?.Name ?? "Unassigned");
        var root = routes.Root;
        view.RouteModelLabel.Text = "Start model: " + (world.Models.Items.FirstOrDefault(model => model.InstanceId == root?.TargetInstanceId)?.Name ?? "unassigned");
        if (view.SceneControlSelector.SelectedItem is null && target is not null && WorldTravelControlEligibility.CanTravel(target))
        {
            view.SceneControlSelector.SelectedItem = target;
        }
    }

    public void Assign()
    {
        if (routes.SelectedPath is not { } path || view.SceneControlSelector.SelectedItem is not WorldModelInstance model)
        {
            view.RouteDesignerStatus.Text = "Select a scene control and a map path first.";
            return;
        }
        if (!SceneControls.Any(item => item.InstanceId == model.InstanceId))
        {
            view.RouteDesignerStatus.Text = "That control is no longer in the scene.";
            return;
        }
        path.TargetInstanceId = model.InstanceId;
        Refresh();
        routes.Draw();
        view.RouteDesignerStatus.Text = "Assigned " + model.Name + " to " + path.Name + ". Click Apply to keep this assignment, then save the Studio view.";
    }

    public void Clear()
    {
        if (routes.SelectedPath is not { } path)
        {
            return;
        }
        path.TargetInstanceId = Guid.Empty;
        Refresh();
        routes.Draw();
        view.RouteDesignerStatus.Text = "Removed the selected path's control assignment. Click Apply to keep the change.";
    }
}
