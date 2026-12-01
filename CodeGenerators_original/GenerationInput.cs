using Catori.Studio.Dev.Data.Data;
using Catori.Studio.Dev.Data.Entities;
using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

/// <summary>Studio resolves persistence before rendering; the renderer never opens a database.</summary>
public sealed class GenerationInput
{
    public required ViewEntity View { get; init; }
    public IReadOnlyList<SceneGeometryViewModel> ScreenGeometrys { get; init; } = [];
    public IReadOnlyList<ViewSceneEntity> Scenes { get; init; } = [];
    public IReadOnlyList<ViewEntity> Views { get; init; } = [];
    public IReadOnlyList<ViewSceneEntity> AllScenes { get; init; } = [];
    public Dictionary<long, PathProductionSettings> PathSettings { get; init; } = [];
    public Dictionary<long, ScenePartAssignment> Parts { get; init; } = [];
    public Dictionary<long, StudioViewComponentModel> Components { get; init; } = [];
    public Dictionary<long, RobotPathAssignment> Robots { get; init; } = [];
    public Dictionary<int, string> PartImages { get; init; } = [];
    public long Version { get; init; }
}
