using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public static class AttachmentPointDocument
{
    public static void Validate(IEnumerable<AttachmentPointDefinition> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        var ids = new HashSet<Guid>();
        foreach (var point in points)
        {
            if (point is null || point.Id == Guid.Empty || !ids.Add(point.Id) || string.IsNullOrWhiteSpace(point.Name)
                || point.Description is null || !Enum.IsDefined(point.Type)
                || new[] { point.X, point.Y, point.Z, point.RotationX, point.RotationY, point.RotationZ }.Any(value => !double.IsFinite(value)))
            {
                throw new ArgumentException("Invalid attachment point: names, unique IDs and finite coordinates are required.");
            }
        }
    }

    public static AttachmentPointCollection Copy(IEnumerable<AttachmentPointDefinition> points, bool newIds = false)
    {
        var entries = points.ToList();
        Validate(entries);
        var result = new AttachmentPointCollection();
        foreach (var point in entries)
        {
            result.Add(new AttachmentPointDefinition
            {
                Id = newIds ? Guid.NewGuid() : point.Id,
                Name = point.Name,
                Description = point.Description,
                X = point.X,
                Y = point.Y,
                Z = point.Z,
                RotationX = point.RotationX,
                RotationY = point.RotationY,
                RotationZ = point.RotationZ,
                Type = point.Type,
                CompatibilityCategory = point.CompatibilityCategory
            });
        }
        return result;
    }

    public static bool CanConnect(AttachmentPointDefinition source, AttachmentPointDefinition target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        return source.Type != AttachmentPointType.Target && target.Type != AttachmentPointType.Source
            && (string.IsNullOrWhiteSpace(source.CompatibilityCategory) || string.IsNullOrWhiteSpace(target.CompatibilityCategory)
                || string.Equals(source.CompatibilityCategory, target.CompatibilityCategory, StringComparison.OrdinalIgnoreCase));
    }
}
