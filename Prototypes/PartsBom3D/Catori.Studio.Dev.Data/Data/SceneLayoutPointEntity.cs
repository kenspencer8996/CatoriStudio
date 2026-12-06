namespace ViewDesignerTool.Objects.Data
{
    public class SceneLayoutPointEntity
    {
        public long ViewLayoutPointId { get; set; }
        public long SceneGeometryId { get; set; }
        public long ViewId { get; set; }
        public long PointIndex { get; set; }
        public string? PointRole { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public string HorizontalPosition { get; set; } = string.Empty;
        public string VerticalPosition { get; set; } = string.Empty;
        public double? RotationDegrees { get; set; }
        public string? CreatedAt { get; set; }
        public string? UpdatedAt { get; set; }
        public string? Notes { get; set; }
        public string? Color { get; set; }
        public bool? IsVisible { get; set; }
    }
}
