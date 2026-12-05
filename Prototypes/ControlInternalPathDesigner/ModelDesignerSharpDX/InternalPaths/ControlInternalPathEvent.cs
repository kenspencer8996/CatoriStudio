namespace ModelDesignerSharpDX.InternalPaths;
public sealed record ControlInternalPathEvent(Guid ExecutionId, Guid ControlInstanceId, Guid SequenceId, Guid StepId, Guid TravelerInstanceId, ControlInternalPathEventKind Kind, double ElapsedSeconds);
