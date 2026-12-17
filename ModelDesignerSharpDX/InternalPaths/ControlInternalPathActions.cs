using CatoriInterfaces;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathActions
{
    public static ControlInternalPathEventKind[] Kinds(ControlInternalPathStep? step)
    {
        if (step is null)
        {
            return new[] { ControlInternalPathEventKind.SequenceStarted, ControlInternalPathEventKind.SequenceCompleted };
        }
        return step.Kind == ControlInternalPathStepKind.Pause
            ? new[] { ControlInternalPathEventKind.StepEntered, ControlInternalPathEventKind.StepExited, ControlInternalPathEventKind.PauseStarted, ControlInternalPathEventKind.PauseCompleted }
            : new[] { ControlInternalPathEventKind.StepEntered, ControlInternalPathEventKind.StepExited };
    }
    public static void Validate(IEnumerable<ControlInternalPathEventBinding> bindings, ControlInternalPathStep? step)
    {
        var entries = bindings.ToArray();
        if (entries.Any(entry => entry.BindingId == Guid.Empty || !Kinds(step).Contains(entry.Kind))
            || entries.Select(entry => entry.BindingId).Distinct().Count() != entries.Length)
        {
            throw new ArgumentException("Event bindings require unique IDs and an event applicable to their sequence or step.");
        }
        foreach (var entry in entries)
        {
            _ = KeyframeCommands.Read(entry.ActionJson);
        }
    }
    public static WorldPathKeyframe Copy(WorldPathKeyframe frame, Guid target)
    {
        return new WorldPathKeyframe
        {
            PositionPercent = frame.PositionPercent,
            Action = frame.Action,
            StartPathId = frame.StartPathId,
            Angle = frame.Angle,
            Duration = frame.Duration,
            ParametersJson = frame.ParametersJson,
            TargetInstanceId = target
        };
    }
}
