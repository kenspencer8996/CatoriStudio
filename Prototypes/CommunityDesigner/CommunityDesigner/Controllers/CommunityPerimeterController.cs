using System.Windows;
using CommunityDesigner.Models;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
namespace CommunityDesigner.Controllers;
public sealed class CommunityPerimeterController
{
    private readonly CommunityDesignerWindow view;
    public CommunityPerimeterController(CommunityDesignerWindow view)
    {
        this.view = view;
    }
    public bool Add()
    {
        view.Controller.EdgeStreets.Cancel();
        view.Controller.Buildings.Cancel();
        var world = view.CommunitySurface;
        if (world.Models.Items.Any(CommunityStreetRoles.IsOutside))
        {
            view.CommunityStatus.Text = "Outside streets already exist. Select them from Edge streets to edit them; another perimeter was not added.";
            return false;
        }
        string before = view.Controller.Files.Capture();
        bool changed = false;
        try
        {
            var endpoints = view.Controller.Connections.Endpoints();
            var free = endpoints.Where(e => !view.Controller.Connections.Occupied(e) && !endpoints.Any(other => other.InstanceId != e.InstanceId && (other.Position - e.Position).Length < .05)).ToArray();
            var occupied = world.Models.Items.Select(m =>
            {
                var b = world.Models.GetControl(m.InstanceId).WorldBounds;
                return new CommunityOccupiedArea(m.InstanceId, new Rect(b.X, b.Y, b.SizeX, b.SizeY));
            }).ToArray();
            var plan = CommunityPerimeterGenerator.Generate(free, occupied);
            changed = true;
            foreach (var model in plan.Models)
            {
                world.Models.Add(model);
            }
            foreach (var path in plan.Paths)
            {
                world.Paths.Items.Add(path);
            }
            foreach (var connection in plan.Connections)
            {
                view.Controller.Connections.Connections.Add(connection);
            }
            // The same operation connects both new perimeter pieces and the original road ends.
            if (!view.Controller.Routes.AddAll(false))
            {
                throw new ArgumentException(view.CommunityStatus.Text);
            }
            world.Models.Select(plan.Streets[0].Instance);
            view.Controller.Camera.FrameAll();
            int entrances = plan.Streets.Count(s => s.Definition.Name == "Outside T-junction");
            view.CommunityStatus.Text = $"Added connected outside streets with {entrances} street entrances. Select an outside or edge component from Edge streets to edit it. Blocked, angled or incompatible street ends remain unchanged.";
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or FormatException)
        {
            if (changed)
            {
                view.Controller.Files.Restore(before);
            }
            view.CommunityStatus.Text = error.Message;
            return false;
        }
    }
}
