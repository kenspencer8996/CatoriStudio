using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
namespace ModelDesignerSharpDX.Services;
public static class WorldTransformHandlePicking
{
    public static Point? Project(Viewport3DX viewport, Point3D point)
    {
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera camera || viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0)
        {
            return null;
        }
        var matrix = camera.GetViewProjectionMatrix3D(viewport.ActualWidth / viewport.ActualHeight);
        double depth = point.X * matrix.M14 + point.Y * matrix.M24 + point.Z * matrix.M34 + matrix.M44;
        if (depth <= 0)
        {
            return null;
        }
        var p = matrix.Transform(point);
        return new Point((p.X + 1) * viewport.ActualWidth / 2, (1 - p.Y) * viewport.ActualHeight / 2);
    }
    public static string? HitTest(Viewport3DX viewport, GroupModel3D? handles, Point pointer)
    {
        if (handles is null || handles.Visibility != Visibility.Visible)
        {
            return null;
        }
        foreach(var hit in viewport.FindHits(pointer).OrderBy(h=>h.Distance))
        {
            var node=(hit.ModelHit as Element3D)?.SceneNode ?? hit.ModelHit as HelixToolkit.SharpDX.Model.Scene.SceneNode;
            foreach(var handle in handles.Children)
                for(var parent=node;parent is not null;parent=parent.Parent)
                    if(ReferenceEquals(parent,handle.SceneNode) && handle.Name?.StartsWith("WorldHandle",StringComparison.Ordinal)==true)
                        return handle.Name[11..];
        }
        string? mode = null;
        double nearest = 20;
        foreach (var handle in handles.Children)
        {
            if (handle.Name is null || !handle.Name.StartsWith("WorldHandle", StringComparison.Ordinal))
            {
                continue;
            }
            var screen = Project(viewport, handle.Transform.Transform(new Point3D()));
            if (screen is Point point && (point - pointer).Length < nearest)
            {
                nearest = (point - pointer).Length;
                mode = handle.Name[11..];
            }
        }
        return mode;
    }
    public static double Size(Viewport3DX viewport, Point3D center, double minimum)
    {
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera camera)
        {
            return minimum;
        }
        var right = Vector3D.CrossProduct(camera.LookDirection, camera.UpDirection);
        if (right.Length < .000001)
        {
            return minimum;
        }
        right.Normalize();
        var a = Project(viewport, center);
        var b = Project(viewport, center + right);
        double pixels = a is Point start && b is Point end ? (end - start).Length : 0;
        return pixels > .000001 ? Math.Max(minimum, 10 / pixels) : minimum;
    }
}
