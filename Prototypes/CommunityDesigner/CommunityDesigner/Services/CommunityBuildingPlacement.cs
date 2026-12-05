using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityBuildingPlacement
{
    public static WorldModelInstance Prepare(CommunityBuildingChoice choice, WorldModelInstance? lot, CommunitySceneSnapshot source, Point3D position)
    {
        var definition = BuildingDocument.Clone(choice.Definition ?? throw new ArgumentException("Choose a valid building definition."), true);
        double scale = 1;
        double angle = 0;
        var bounds = choice.Bounds;
        if (lot is not null)
        {
            var parcel = IndustrialLotDocument.Read(lot.ModelPath);
            scale = Math.Min(1, Math.Min((parcel.Width - 6) / bounds.SizeX, (parcel.Depth - 6) / bounds.SizeY));
            if (!double.IsFinite(scale) || scale < .05)
            {
                throw new ArgumentException("The selected building cannot fit this lot. Enlarge the lot or choose a smaller building.");
            }
            position = new Point3D(0, 0, .21);
            if (source.Geometry.TryGetValue(parcel.FrontageStreetInstanceId, out var road))
            {
                var inverse = source.Geometry[lot.InstanceId].Transform;
                inverse.Invert();
                var center = inverse.Transform(new Point3D(road.Bounds.X + road.Bounds.SizeX / 2, road.Bounds.Y + road.Bounds.SizeY / 2, road.Bounds.Z));
                angle = center.Y > 0 ? 180 : 0;
            }
        }
        var rotation = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), angle));
        var centerOffset = rotation.Transform(new Vector3D((bounds.X + bounds.SizeX / 2) * scale, (bounds.Y + bounds.SizeY / 2) * scale, bounds.Z * scale));
        return new WorldModelInstance { Name = System.IO.Path.GetFileNameWithoutExtension(choice.Path) + (lot is null ? "" : " / " + lot.Name), ModelPath = BuildingDocument.Encode(definition), SourceYUp = false, ParentInstanceId = lot?.InstanceId ?? Guid.Empty, X = position.X - centerOffset.X, Y = position.Y - centerOffset.Y, Z = position.Z - centerOffset.Z, RotationZ = angle, ScaleX = scale, ScaleY = scale, ScaleZ = scale };
    }
}
