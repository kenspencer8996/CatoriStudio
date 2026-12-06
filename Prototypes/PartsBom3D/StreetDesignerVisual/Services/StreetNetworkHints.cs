using System.Numerics;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using StreetDesignerVisual.Controllers;
using StreetDesignerVisual.Views;
namespace StreetDesignerVisual.Services;
public sealed class StreetNetworkHints : IDisposable
{
    private readonly StreetNetworkWindow view;
    private readonly StreetNetworkConnectionController connections;
    private readonly GroupModel3D visuals;
    public StreetNetworkHints(StreetNetworkWindow view, StreetNetworkConnectionController connections)
    {
        this.view = view;
        this.connections = connections;
        visuals = (GroupModel3D)view.FindResource("NetworkSnapVisuals");
        view.NetworkSurface.Designer.AddObject(visuals);
        view.NetworkSurface.Models.Changed += Refresh;
        view.NetworkSurface.Models.SelectionChanged += Refresh;
    }
    public void Refresh()
    {
        var dots = (PointGeometryModel3D)visuals.Children[0];
        var line = (LineGeometryModel3D)visuals.Children[1];
        dots.Geometry = null;
        line.Geometry = null;
        if (!connections.Enabled || view.NetworkSurface.Models.Selected is not { } selected)
        {
            return;
        }
        var endpoints = connections.Endpoints();
        var moving = endpoints.Where(e => e.InstanceId == selected.InstanceId && !connections.Occupied(e)).ToList();
        var compatible = endpoints.Where(e => !connections.Occupied(e) && (e.InstanceId == selected.InstanceId || moving.Any(a => StreetEndpointGeometry.Compatible(a, e))));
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
        view.NetworkSurface.Models.Changed -= Refresh;
        view.NetworkSurface.Models.SelectionChanged -= Refresh;
        view.NetworkSurface.Designer.RemoveObject(visuals);
    }
}
