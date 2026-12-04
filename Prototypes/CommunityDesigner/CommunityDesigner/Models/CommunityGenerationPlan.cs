using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using CommunityDesigner.Services;
namespace CommunityDesigner.Models;
public sealed class CommunityGenerationPlan
{
    public CommunityGenerationOptions Options { get; }
    public List<CommunityPlannedStreet> Streets { get; } = new();
    public List<WorldModelInstance> Lots { get; } = new();
    public List<CommunityConnection> Connections { get; } = new();
    public List<WorldPathDefinition> Paths { get; } = new();
    public IEnumerable<WorldModelInstance> Models => Streets.Select(s => s.Instance).Concat(Lots);
    public CommunityGenerationPlan(CommunityGenerationOptions options)
    {
        Options = options;
    }
    public string ToDocument()
    {
        return CommunityDocument.Write(SceneWorldDocument.Write("{}", Models, Paths), Connections, true, Options.Name);
    }
}
