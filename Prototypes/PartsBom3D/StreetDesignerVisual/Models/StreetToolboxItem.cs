namespace StreetDesignerVisual.Models;
public sealed record StreetToolboxItem(string Preset, string Label, string Icon, string ToolTip)
{
    public string IconSource => "/StreetDesignerVisual;component" + Icon;
}
