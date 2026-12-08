using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed record ControlInternalPathStepPlan(Guid StepId, string Name, ControlInternalPathStepKind Kind, double StartSeconds, WorldPathDefinition Path);
