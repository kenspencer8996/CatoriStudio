using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public static class WorldPathMetrics
{
    public static double Length(WorldPathDefinition path)
    {
        double length = 0;
        for (int index = 1; index < path.Points.Count; index++)
        {
            length += (path.Points[index].Position - path.Points[index - 1].Position).Length;
        }
        return length;
    }
    public static System.Windows.Media.Media3D.Point3D PositionAtPercent(WorldPathDefinition path, double percent)
    {
        if (path.Points.Count == 0)
        {
            throw new ArgumentException("The path has no points.");
        }
        if (!double.IsFinite(percent) || percent < 0 || percent > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percent));
        }
        double remaining = Length(path) * percent / 100;
        for (int index = 1; index < path.Points.Count; index++)
        {
            var start = path.Points[index - 1].Position;
            var delta = path.Points[index].Position - start;
            double length = delta.Length;
            if (length > 0 && remaining <= length)
            {
                return start + delta * (remaining / length);
            }
            remaining -= length;
        }
        return path.Points[^1].Position;
    }
    public static double JointPercent(WorldPathDefinition path, int index)
    {
        if (index < 0 || index >= path.Points.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
        double total = 0;
        double distance = 0;
        for (int point = 1; point < path.Points.Count; point++)
        {
            total += (path.Points[point].Position - path.Points[point - 1].Position).Length;
            if (point <= index)
            {
                distance = total;
            }
        }
        return total > 0 ? distance / total * 100 : 0;
    }
}
