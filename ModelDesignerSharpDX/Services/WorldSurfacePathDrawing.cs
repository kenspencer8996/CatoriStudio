using System.Windows;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf.SharpDX;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldSurfacePathDrawing
{
    public static int LiftAboveLots(WorldPathDefinition path, ModelWorld world)
    {
        int changed=0;
        foreach(var point in path.Points)
        foreach(var model in world.Items.Where(m=>IndustrialLotDocument.IsLot(m.ModelPath)))
        {
            var control=world.GetControl(model.InstanceId);
            var inverse=control.Transform.Value;if(!inverse.HasInverse)continue;inverse.Invert();
            var local=inverse.Transform(point.Position);var lot=IndustrialLotDocument.Read(model.ModelPath);
            if(Math.Abs(local.X)>lot.Width/2 || Math.Abs(local.Y)>lot.Depth/2)continue;
            double top=control.Transform.Transform(new Point3D(local.X,local.Y,.35)).Z;
            if(point.Z<top){point.Z=top;changed++;}
        }
        return changed;
    }
    public static bool AddPoint(WorldPathDefinition path, ModelWorld world, Viewport3DX viewport, Point pointer, double height)
    {
        var candidates = viewport.FindHits(pointer).Select(hit => new Point3D(hit.PointHit.X, hit.PointHit.Y, hit.PointHit.Z)).ToList();
        foreach (var model in world.Items.Where(m => m.IsVisible))
        {
            var control = world.GetControl(model.InstanceId);
            var provider = control.Children.OfType<IWorldPathProvider>().FirstOrDefault();
            if (provider is null || provider.Centerline.Count == 0 || control.Transform.Inverse is not { } inverse)
            {
                continue;
            }
            var normal = Vector3D.CrossProduct(control.Transform.Transform(new Vector3D(1, 0, 0)), control.Transform.Transform(new Vector3D(0, 1, 0)));
            var projected = WorldPathDrawing.ProjectToPlane(viewport, pointer, control.Transform.Transform(provider.Centerline[0]), normal);
            if (projected is Point3D point)
            {
                var local = inverse.Transform(point);
                var bounds = control.LocalBounds;
                if (local.X >= bounds.X && local.X <= bounds.X + bounds.SizeX && local.Y >= bounds.Y && local.Y <= bounds.Y + bounds.SizeY)
                {
                    candidates.Add(point);
                }
            }
        }
        if (candidates.Count == 0 || viewport.Camera is not HelixToolkit.Wpf.SharpDX.ProjectionCamera camera)
        {
            return WorldPathDrawing.AddPointInView(path, viewport, pointer, height);
        }
        var nearest = candidates.OrderBy(p => (p - camera.Position).LengthSquared).First();
        path.Points.Add(new WorldPathPoint { X = nearest.X, Y = nearest.Y, Z = nearest.Z + .15 });
        return true;
    }
}
