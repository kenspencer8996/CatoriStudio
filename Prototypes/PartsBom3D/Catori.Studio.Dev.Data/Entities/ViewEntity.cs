namespace Catori.Studio.Dev.Data.Entities
{
    public class ViewEntity
    {
        public long ViewId { get; set; }
        public string ViewName { get; set; } = "";
        public ViewWorldType WorldType { get; set; } = ViewWorldType.TwoDimensional;
        public List<ViewWorldModelEntity> WorldModels { get; set; } = new();
        public string WorldPathsJson { get; set; } = "[]";
        public string ViewType { get; set; } = "";
        public string CreatedAt { get; set; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        public string? Description { get; set; }
        public string LaunchButtonImagePath { get; set; } = "";
        public bool LaunchButtonTransparent { get; set; } = true;
        public bool CreateStartupButton { get; set; }
        public bool AutoBuildAndRun { get; set; }
    }
}
