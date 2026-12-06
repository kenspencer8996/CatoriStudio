using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ProjectionCamera = HelixToolkit.Wpf.SharpDX.ProjectionCamera;

namespace RoomDesignerSharpDX.Services;

public static class AvatarPicking
{
    public static ModelPlacement? Find(Viewport3DX viewport, ModelScene models, Point point, double maximumDistance)
    {
        if (viewport.Camera is not ProjectionCamera camera)
        {
            return null;
        }
        var forward = camera.LookDirection;
        forward.Normalize();
        var origin = viewport.UnProjectOnPlane(point, camera.Position + forward * camera.NearPlaneDistance, forward);
        var second = viewport.UnProjectOnPlane(point, camera.Position + forward * (camera.NearPlaneDistance + 1), forward);
        if (origin is null || second is null)
        {
            return null;
        }
        var direction = second.Value - origin.Value;
        direction.Normalize();
        ModelPlacement? selected = null;
        foreach (var model in models.Items.Where(model => model.IsAvatar))
        {
            var control = models.GetControl(model.Id);
            if (!control.IsPrepared || control.MotionBounds.IsEmpty)
            {
                continue;
            }
            var bounds = control.MotionBounds;
            double near = 0;
            double far = camera.FarPlaneDistance;
            if (Slab(origin.Value.X, direction.X, bounds.X, bounds.X + bounds.SizeX, ref near, ref far)
                && Slab(origin.Value.Y, direction.Y, bounds.Y, bounds.Y + bounds.SizeY, ref near, ref far)
                && Slab(origin.Value.Z, direction.Z, bounds.Z, bounds.Z + bounds.SizeZ, ref near, ref far))
            {
                double distance = (origin.Value - camera.Position).Length + near;
                if (distance < maximumDistance)
                {
                    selected = model;
                    maximumDistance = distance;
                }
            }
        }
        return selected;
    }

    private static bool Slab(double origin, double direction, double minimum, double maximum, ref double near, ref double far)
    {
        if (Math.Abs(direction) < 1e-10)
        {
            return origin >= minimum && origin <= maximum;
        }
        double first = (minimum - origin) / direction;
        double second = (maximum - origin) / direction;
        near = Math.Max(near, Math.Min(first, second));
        far = Math.Min(far, Math.Max(first, second));
        return near <= far;
    }
}
