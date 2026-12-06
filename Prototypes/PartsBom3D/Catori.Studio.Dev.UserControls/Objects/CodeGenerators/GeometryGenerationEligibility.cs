using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class GeometryGenerationEligibility
{
    public static bool IsUndrawnHotspot(SceneGeometryViewModel item)
    {
        return string.Equals(item.MajorItemType, "Hotspot", StringComparison.OrdinalIgnoreCase)
            && item.CurrentPoints.Count == 0
            && item.Width == 0 && item.Height == 0;
    }
}
