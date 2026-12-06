using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public interface IWorldPathInteractionProvider
{
    IReadOnlyList<WorldPathInteraction> PathInteractions { get; }
}
