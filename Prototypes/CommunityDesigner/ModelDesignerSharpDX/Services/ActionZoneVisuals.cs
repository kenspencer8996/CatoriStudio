using System.Numerics;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;

public sealed class ActionZoneVisuals
{
    private readonly GroupModel3D root;
    public ActionZoneVisuals(GroupModel3D root)
    {
        this.root = root;
    }
    public bool Visible
    {
        set => root.Visibility = value ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }
    public void Update(IEnumerable<ActionZone> zones, ActionZone? selected)
    {
        var all = new LineBuilder();
        var highlight = new LineBuilder();
        foreach (var zone in zones)
        {
            Outline(ReferenceEquals(zone, selected) ? highlight : all, zone);
        }
        ((LineGeometryModel3D)root.Children[0]).Geometry = all.ToLineGeometry3D();
        ((LineGeometryModel3D)root.Children[1]).Geometry = highlight.ToLineGeometry3D();
    }
    public void Preview(ActionZone? zone)
    {
        var lines = new LineBuilder();
        if (zone is not null)
        {
            Outline(lines, zone);
        }
        ((LineGeometryModel3D)root.Children[2]).Geometry = lines.ToLineGeometry3D();
    }
    private static void Outline(LineBuilder lines, ActionZone zone)
    {
        float z = (float)(zone.FloorZ + .025);
        var a = new Vector3((float)zone.X1, (float)zone.Y1, z);
        var b = new Vector3((float)zone.X2, (float)zone.Y1, z);
        var c = new Vector3((float)zone.X2, (float)zone.Y2, z);
        var d = new Vector3((float)zone.X1, (float)zone.Y2, z);
        lines.AddLine(a, b);
        lines.AddLine(b, c);
        lines.AddLine(c, d);
        lines.AddLine(d, a);
    }
}
