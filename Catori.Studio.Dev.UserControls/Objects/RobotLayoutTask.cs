using ViewDesignerTool.Objects.Data;

namespace ViewDesignerUserControls.Objects;

public sealed record RobotLayoutTask(
    SceneGeometryViewModel Robot,
    SceneGeometryViewModel? PickupPath,
    SceneGeometryViewModel? DropPath,
    IReadOnlyList<RobotPoseEntity> Poses);
