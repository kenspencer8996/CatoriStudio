using CatoriInterfaces;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public static class ControlInternalPathActionValidation
{
    public static void Validate(ModelWorld world, Guid ownerId, ControlInternalPathSequence sequence, IReadOnlyList<ControlInternalPathStepPlan> plan)
    {
        IKeyframeAnimatable owner = world.GetControl(ownerId);
        foreach (var binding in sequence.Events.Concat(sequence.Steps.SelectMany(step => step.Events)))
        {
            KeyframeCommands.Validate(owner, KeyframeCommands.Read(binding.ActionJson));
        }
        foreach (var frame in plan.SelectMany(step => step.Path.Keyframes))
        {
            KeyframeCommands.Validate(world.GetControl(frame.TargetInstanceId == Guid.Empty ? ownerId : frame.TargetInstanceId), KeyframeCommands.Read(frame.Json));
        }
    }
}
