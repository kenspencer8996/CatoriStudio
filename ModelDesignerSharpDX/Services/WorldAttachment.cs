using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldAttachment
{
    public static Matrix3D Read(double[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Length == 0)
        {
            return Matrix3D.Identity;
        }
        if (values.Length != 16 || values.Any(value => !double.IsFinite(value)))
        {
            throw new ArgumentException("Invalid object attachment transform.");
        }
        var matrix = new Matrix3D(values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7], values[8], values[9], values[10], values[11], values[12], values[13], values[14], values[15]);
        if (!matrix.HasInverse || matrix.M14 != 0 || matrix.M24 != 0 || matrix.M34 != 0 || matrix.M44 != 1)
        {
            throw new ArgumentException("Object attachments need an invertible affine transform.");
        }
        return matrix;
    }
    public static double[] Write(Matrix3D m)
    {
        return new[] { m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.OffsetX, m.OffsetY, m.OffsetZ, m.M44 };
    }
    public static void Validate(IEnumerable<WorldModelInstance> models)
    {
        var entries = models.ToDictionary(model => model.InstanceId);
        foreach (var model in entries.Values)
        {
            Read(model.AttachmentTransform);
            AttachmentPointDocument.Validate(model.AttachmentPoints);
            var visited = new HashSet<Guid> { model.InstanceId };
            var parent = model.ParentInstanceId;
            while (parent != Guid.Empty)
            {
                if (!visited.Add(parent) || !entries.TryGetValue(parent, out var owner))
                {
                    throw new ArgumentException("Object attachments must reference scene objects without cycles.");
                }
                parent = owner.ParentInstanceId;
            }
        }
    }
}
