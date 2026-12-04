namespace CommunityDesigner.Models;
public sealed record CommunityToolboxItem(string Preset, string Label, string Icon, string ToolTip)
{
    public string IconSource => "/CommunityDesigner;component" + Icon;
}
