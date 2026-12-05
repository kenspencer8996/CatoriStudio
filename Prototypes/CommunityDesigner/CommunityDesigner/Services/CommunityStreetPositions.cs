using System.Globalization;
using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityStreetPositions
{
    public const double MinimumGap = 190;
    public static double[] Rows(CommunityStreetSpacing spacing, int count)
    {
        return Resolve(count, spacing.Even, spacing.RowGap, spacing.RowCenter, spacing.RowPositions, "row Y");
    }
    public static double[] Columns(CommunityStreetSpacing spacing, int count)
    {
        return Resolve(count, spacing.Even, spacing.ColumnGap, spacing.ColumnCenter, spacing.ColumnPositions, "column X");
    }
    private static double[] Resolve(int count, bool even, double gap, double center, string specific, string label)
    {
        if (!double.IsFinite(gap) || gap < MinimumGap || gap > 100000 || !double.IsFinite(center) || Math.Abs(center) > 100000)
        {
            throw new ArgumentException("Street gaps must be 190–100,000 feet; centers must be within ±100,000 feet.");
        }
        double[] positions;
        if (even)
        {
            positions = Enumerable.Range(0, count).Select(i => center + (i - (count - 1) / 2.0) * gap).ToArray();
        }
        else
        {
            var values = specific.Length == 0 ? Array.Empty<string>() : specific.Split(';');
            if (values.Length != count)
            {
                throw new ArgumentException($"Enter one {label} position for each street.");
            }
            positions = values.Select(v => double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? number : double.NaN).ToArray();
        }
        Validate(positions, label);
        return positions;
    }
    public static void Validate(IReadOnlyList<double> positions, string label)
    {
        if (positions.Any(p => !double.IsFinite(p) || Math.Abs(p) > 100000))
        {
            throw new ArgumentException($"Use finite {label} positions within ±100,000 feet.");
        }
        if (positions.Skip(1).Where((p, i) => p - positions[i] < MinimumGap).Any())
        {
            throw new ArgumentException($"{label} positions must increase in row order and leave at least 190 feet between streets.");
        }
    }
    public static string Encode(IEnumerable<double> positions)
    {
        return string.Join(";", positions.Select(p => p.ToString("R", CultureInfo.InvariantCulture)));
    }
}
