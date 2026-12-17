using System.Numerics;
using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Views;

namespace ModelDesignerSharpDX.Controllers;

public sealed class WorldSelectionHighlightController : IDisposable
{
    private readonly ModelWorldSharpDXUC view;
    private readonly GroupModel3D visuals;
    private readonly LineGeometryModel3D outlines;
    private bool disposed;

    public WorldSelectionHighlightController(ModelWorldSharpDXUC view, GroupModel3D visuals, LineGeometryModel3D outlines)
    {
        this.view = view;
        this.visuals = visuals;
        this.outlines = outlines;
    }

    public void Attach(ModelDesignerSharpDXUC viewer)
    {
        viewer.AddObject(visuals);
        Refresh();
    }

    public void Detach(ModelDesignerSharpDXUC viewer)
    {
        viewer.RemoveObject(visuals);
        outlines.Geometry = null;
        visuals.Visibility = Visibility.Collapsed;
    }

    public void Refresh()
    {
        if (disposed)
        {
            return;
        }
        var lines = new LineBuilder();
        int count = 0;
        if (view.IsEditing && view.AllowModelManipulation)
        {
            var selected = view.ObjectSelection.Selected().ToHashSet();
            foreach (var model in view.Models.Items.Where(model => selected.Contains(model.InstanceId) && model.IsVisible))
            {
                var control = view.Models.GetControl(model.InstanceId);
                var bounds = control.WorldBounds;
                if (control.Visibility != Visibility.Visible || bounds.IsEmpty)
                {
                    continue;
                }
                count++;
                for (int corner = 0; corner < 8; corner++)
                {
                    for (int axis = 1; axis <= 4; axis *= 2)
                    {
                        if ((corner & axis) == 0)
                        {
                            lines.AddLine(Corner(bounds, corner), Corner(bounds, corner | axis));
                        }
                    }
                }
            }
        }
        outlines.Geometry = count == 0 ? null : lines.ToLineGeometry3D();
        visuals.Visibility = count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    private static Vector3 Corner(Rect3D bounds, int corner)
    {
        return new Vector3((float)(bounds.X + ((corner & 1) == 0 ? 0 : bounds.SizeX)),
            (float)(bounds.Y + ((corner & 2) == 0 ? 0 : bounds.SizeY)),
            (float)(bounds.Z + ((corner & 4) == 0 ? 0 : bounds.SizeZ)));
    }

    public void Dispose()
    {
        disposed = true;
        outlines.Geometry = null;
        visuals.Dispose();
    }
}
