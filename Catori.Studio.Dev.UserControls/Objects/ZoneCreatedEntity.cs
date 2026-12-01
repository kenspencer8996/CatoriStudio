using ViewDesignerUserControls.Objects.Enums;

namespace ViewDesignerUserControls.Objects
{
    public class ZoneCreatedEntity
    {
        public string Name { get; set; } = "";
        public UIZoneTypes ZoneType { get; set; } = UIZoneTypes.None;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public double RotationDegrees { get; set; }
        public double Length { get; set; }
    }
}
