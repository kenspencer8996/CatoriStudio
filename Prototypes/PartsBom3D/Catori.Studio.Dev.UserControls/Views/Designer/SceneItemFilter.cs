using Catori.Studio.Dev.UserControls.ViewModels;

namespace ViewDesignerUserControls.Views;

public static class SceneItemFilter
{
    public static bool Matches(SceneGeometryViewModel item, string? search)
    {
        string filter = search?.Trim() ?? string.Empty;
        return filter.Length == 0
            || (item.ItemName ?? string.Empty).Contains(filter, StringComparison.OrdinalIgnoreCase)
            || (item.ItemType ?? string.Empty).Contains(filter, StringComparison.OrdinalIgnoreCase)
            || (item.MajorItemType ?? string.Empty).Contains(filter, StringComparison.OrdinalIgnoreCase)
            || item.SceneGeometryId.ToString(System.Globalization.CultureInfo.InvariantCulture).Contains(filter, StringComparison.OrdinalIgnoreCase);
    }
}
