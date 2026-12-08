using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathInheritedKeyframes
{
    public static void Apply(IReadOnlyList<ControlInternalPathStepPlan> plan, IEnumerable<WorldPathKeyframe> frames, Guid travelerId)
    {
        var movements = plan.Where(step => step.Kind == ControlInternalPathStepKind.Movement).ToArray();
        double total = movements.Sum(step => ControlInternalPathInsertion.Length(step.Path));
        foreach (var frame in frames)
        {
            double distance = frame.PositionPercent / 100 * total;
            double before = 0;
            foreach (var movement in movements)
            {
                double length = ControlInternalPathInsertion.Length(movement.Path);
                if (distance <= before + length + .000001 || movement == movements[^1])
                {
                    var copy = ControlInternalPathActions.Copy(frame, frame.TargetInstanceId == Guid.Empty ? travelerId : frame.TargetInstanceId);
                    copy.PositionPercent = Math.Clamp((distance - before) / length * 100, 0, 100);
                    movement.Path.Keyframes.Add(copy);
                    break;
                }
                before += length;
            }
        }
    }
}
