namespace ViewDesignerTool.Objects
{
    public class AppSettings
    {
        public bool LogKeyframeExecution { get; set; }
        public string LastRouteName { get; set; } = "";
        public long LastSceneId { get; set; } = 0;
        public string LastFileName { get; set; } = "";
        public string LastItemType { get; set; } = "";
        public string LastAvatarProjectPath { get; set; } = "";
    }
}

