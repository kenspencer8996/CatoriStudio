using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class AttachmentPointTransforms
{
    public static Matrix3D LocalToModel(AttachmentPointDefinition point)
    {
        ArgumentNullException.ThrowIfNull(point);
        var matrix = Matrix3D.Identity;
        matrix.Rotate(new Quaternion(new Vector3D(1, 0, 0), point.RotationX));
        matrix.Rotate(new Quaternion(new Vector3D(0, 1, 0), point.RotationY));
        matrix.Rotate(new Quaternion(new Vector3D(0, 0, 1), point.RotationZ));
        matrix.Translate(new Vector3D(point.X, point.Y, point.Z));
        return matrix;
    }

    public static AttachmentPointFrame ToWorld(AttachmentPointDefinition point, Matrix3D ownerToWorld)
    {
        var matrix = LocalToModel(point);
        WorldAttachment.Read(WorldAttachment.Write(ownerToWorld));
        matrix.Append(ownerToWorld);
        return new AttachmentPointFrame(matrix);
    }

    // Inverse mapping for precise entry and the future movement-handle editor.
    public static Point3D ToModelPosition(Point3D worldPosition, Matrix3D ownerToWorld)
    {
        if (!double.IsFinite(worldPosition.X) || !double.IsFinite(worldPosition.Y) || !double.IsFinite(worldPosition.Z))
        {
            throw new ArgumentException("World coordinates must be finite.");
        }
        var inverse = WorldAttachment.Read(WorldAttachment.Write(ownerToWorld));
        inverse.Invert();
        var result = inverse.Transform(worldPosition);
        if (!double.IsFinite(result.X) || !double.IsFinite(result.Y) || !double.IsFinite(result.Z))
        {
            throw new ArgumentException("The transform produces coordinates outside the supported range.");
        }
        return result;
    }
}
