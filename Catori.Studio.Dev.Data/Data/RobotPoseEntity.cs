namespace ViewDesignerTool.Objects.Data
{
    public class RobotPoseEntity
    {
        public long RobotPoseId { get; set; }
        public long SceneGeometryId { get; set; }
        public string PoseName { get; set; } = string.Empty;
        public string Pose { get; set; } = "[]";
    }
}
