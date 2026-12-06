using CatoriInterfaces;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathEventProcessor
{
    private readonly ModelWorld world;
    public event Action<ControlInternalPathEvent>? Reported;
    public event Action<ControlInternalPathLogEntry>? Logged;
    public event Action<Guid>? ActionExecuted;
    public ControlInternalPathEventProcessor(ModelWorld world)
    {
        this.world = world;
    }
    public void Raise(ControlInternalPathEvent context, IEnumerable<ControlInternalPathEventBinding> bindings)
    {
        Write(context, context.Kind.ToString(), false);
        Reported?.Invoke(context);
        foreach (var binding in bindings.Where(binding => binding.Kind == context.Kind))
        {
            Execute(context.ControlInstanceId, binding.ActionJson, context);
        }
    }
    public void Execute(Guid targetId, string json, ControlInternalPathEvent context)
    {
        IKeyframeAnimatable target = world.GetControl(targetId);
        target.ExecuteKeyframe(json);
        Write(context, "Keyframe -> " + targetId + ": " + json, true);
        ActionExecuted?.Invoke(targetId);
    }
    public void Write(ControlInternalPathEvent context, string message, bool keyframe)
    {
        string identified = $"{context.ElapsedSeconds:0.000}s {message} | control={context.ControlInstanceId} sequence={context.SequenceId} step={context.StepId} traveler={context.TravelerInstanceId} execution={context.ExecutionId}";
        Logged?.Invoke(new ControlInternalPathLogEntry(DateTimeOffset.UtcNow, context, identified, keyframe));
    }
}
