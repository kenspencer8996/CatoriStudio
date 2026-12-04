using System.Numerics;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using CommunityDesigner.Controllers;
using CommunityDesigner.Views;
namespace CommunityDesigner.Services;
public sealed class CommunityHints : IDisposable
{
    private readonly CommunityDesignerWindow view;
    private readonly CommunityConnectionController connections;
    private readonly GroupModel3D visuals;
    public CommunityHints(CommunityDesignerWindow view, CommunityConnectionController connections)
    {
        this.view = view;
        this.connections = connections;
        visuals = (GroupModel3D)view.FindResource("CommunitySnapVisuals");
        view.CommunitySurface.Designer.AddObject(visuals);
        view.CommunitySurface.Models.Changed += Refresh;
        view.CommunitySurface.Models.SelectionChanged += Refresh;
    }
    public void Refresh()
    {
        var dots = (PointGeometryModel3D)visuals.Children[0];
        var line = (LineGeometryModel3D)visuals.Children[1];
        dots.Geometry = null;
        line.Geometry = null;
        if (!connections.Enabled || view.CommunitySurface.Models.Selected is not { } selected)
        {
            return;
        }
        var endpoints = connections.Endpoints();
        var moving = endpoints.Where(e => e.InstanceId == selected.InstanceId && !connections.Occupied(e)).ToList();
        var compatible = endpoints.Where(e => !connections.Occupied(e) && (e.InstanceId == selected.InstanceId || moving.Any(a => CommunityEndpointGeometry.Compatible(a, e))));
        var points = new PointGeometry3D { Positions = new(compatible.Select(e => new Vector3((float)e.Position.X, (float)e.Position.Y, (float)e.Position.Z + 0.5f))) };
        dots.Geometry = points;
        var candidate = connections.Candidate(selected.InstanceId);
        if (candidate is not null)
        {
            var builder = new LineBuilder();
            var a = candidate.Moving.Position;
            var b = candidate.Target.Position;
            builder.AddLine(new Vector3((float)a.X, (float)a.Y, (float)a.Z + 0.5f), new Vector3((float)b.X, (float)b.Y, (float)b.Z + 0.5f));
            line.Geometry = builder.ToLineGeometry3D();
        }
    }
    public void Dispose()
    {
        view.CommunitySurface.Models.Changed -= Refresh;
        view.CommunitySurface.Models.SelectionChanged -= Refresh;
        view.CommunitySurface.Designer.RemoveObject(visuals);
    }
}
