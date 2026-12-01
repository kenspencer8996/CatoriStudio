namespace ViewDesignerUserControls.Controllers;
public partial class ViewDesignerViewController
{
    internal string? KeyframeViewName => _location?.ViewName;
    internal string? KeyframeSceneName => _activeScene?.SceneName;
}
