namespace CommunityDesigner.Services;
public sealed class CommunityCoordinateMap
{
    private readonly double[] from;
    private readonly double[] to;
    public CommunityCoordinateMap(IReadOnlyList<double> oldPositions, IReadOnlyList<double> newPositions)
    {
        if (oldPositions.Count != newPositions.Count)
        {
            throw new ArgumentException("Existing street row/column counts must remain unchanged.");
        }
        if (oldPositions.Any(p => !double.IsFinite(p)) || oldPositions.Skip(1).Where((p, i) => p <= oldPositions[i]).Any())
        {
            throw new ArgumentException("Existing row/column positions must be finite and distinct.");
        }
        CommunityStreetPositions.Validate(newPositions, "new street");
        double radius = oldPositions.Count < 2 ? 90 : Math.Min(90, oldPositions.Skip(1).Select((p, i) => p - oldPositions[i]).Min() / 2 - .001);
        from = oldPositions.SelectMany(p => new[] { p - radius, p, p + radius }).ToArray();
        to = newPositions.SelectMany(p => new[] { p - radius, p, p + radius }).ToArray();
    }
    public double Apply(double value)
    {
        if (from.Length == 0)
        {
            return value;
        }
        if (value <= from[0])
        {
            return value + to[0] - from[0];
        }
        for (int i = 1; i < from.Length; i++)
        {
            if (value <= from[i])
            {
                return to[i - 1] + (value - from[i - 1]) / (from[i] - from[i - 1]) * (to[i] - to[i - 1]);
            }
        }
        return value + to[^1] - from[^1];
    }
}
