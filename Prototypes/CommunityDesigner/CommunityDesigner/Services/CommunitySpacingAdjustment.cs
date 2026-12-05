using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunitySpacingAdjustment
{
    public static string Apply(CommunitySceneSnapshot source, CommunityStreetSpacing spacing)
    {
        var rows = CommunitySpacingAxes.Read(source, true);
        var columns = CommunitySpacingAxes.Read(source, false);
        var mapX = new CommunityCoordinateMap(columns, CommunityStreetPositions.Columns(spacing, columns.Length));
        var mapY = new CommunityCoordinateMap(rows, CommunityStreetPositions.Rows(spacing, rows.Length));
        var models = SceneWorldDocument.ReadModels(source.Document);
        var matrices = source.Geometry.ToDictionary(p => p.Key, p => p.Value.Transform);
        foreach (var model in models.Where(m => m.ParentInstanceId == Guid.Empty))
        {
            bool streetModel = StreetDocument.IsStreet(model.ModelPath);
            var bounds = source.Geometry[model.InstanceId].Bounds;
            double anchorX = streetModel ? model.X : bounds.X + bounds.SizeX / 2;
            double anchorY = streetModel ? model.Y : bounds.Y + bounds.SizeY / 2;
            double dx = mapX.Apply(anchorX) - anchorX;
            double dy = mapY.Apply(anchorY) - anchorY;
            var frame = WorldAttachment.Read(model.AttachmentTransform);
            frame.Invert();
            var localDelta = frame.Transform(new Vector3D(dx, dy, 0));
            model.X += localDelta.X;
            model.Y += localDelta.Y;
            model.Z += localDelta.Z;
            var matrix = matrices[model.InstanceId];
            matrix.OffsetX += dx;
            matrix.OffsetY += dy;
            matrices[model.InstanceId] = matrix;
            if (!StreetDocument.IsStreet(model.ModelPath))
            {
                continue;
            }
            var block = StreetDocument.Read(model.ModelPath);
            var inverse = matrix;
            inverse.Invert();
            foreach (var point in block.Streets.SelectMany(s => s.Centerline.Points).Concat(block.Connections.SelectMany(c => c.Link.Points)))
            {
                var world = source.Geometry[model.InstanceId].Transform.Transform(point.Position);
                var local = inverse.Transform(new Point3D(mapX.Apply(world.X), mapY.Apply(world.Y), world.Z));
                point.X = local.X;
                point.Y = local.Y;
                point.Z = local.Z;
            }
            model.ModelPath = StreetDocument.Encode(block);
        }
        var paths = WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(source.Document));
        foreach (var path in paths)
        {
            bool untouched = path.Keyframes.Count == 0 && StreetPathGeneration.Fingerprint(path) == path.StreetGeneratedFingerprint;
            foreach (var point in path.Points)
            {
                point.X = mapX.Apply(point.X);
                point.Y = mapY.Apply(point.Y);
            }
            if (untouched)
            {
                path.StreetGeneratedFingerprint = StreetPathGeneration.Fingerprint(path);
            }
        }
        var metadata = CommunityDocument.Read(source.Document);
        CommunitySceneRouteRefresh.Refresh(models, matrices, paths, metadata.Connections);
        return SceneWorldDocument.Write(source.Document, models, paths);
    }
}
