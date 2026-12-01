using System.Text.Json;
using CatoriShared.Hotspots;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneItemSessionDefaults
{
    private static string? majorItemType;
    private static HotspotActionType? hotspotAction;

    public static void Apply(SceneGeometryViewModel item)
    {
        if (item.SceneGeometryId != 0)
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(item.MajorItemType) && majorItemType != null)
        {
            item.MajorItemType = majorItemType;
        }
        if (item.MajorItemType == "Hotspot" && item.ItemType is not ("Polygon" or "Rectangle"))
        {
            item.ItemType = "Polygon";
        }
        if (item.MajorItemType == "Hotspot" && string.IsNullOrWhiteSpace(item.MetadataJson) && hotspotAction.HasValue)
        {
            item.MetadataJson = JsonSerializer.Serialize(new HotspotActionDefinition { ActionType = hotspotAction.Value });
        }
    }

    public static void Remember(SceneGeometryViewModel item)
    {
        majorItemType = item.MajorItemType;
        if (item.MajorItemType != "Hotspot" || string.IsNullOrWhiteSpace(item.MetadataJson))
        {
            return;
        }
        var action = JsonSerializer.Deserialize<HotspotActionDefinition>(item.MetadataJson);
        if (action != null)
        {
            hotspotAction = action.ActionType;
        }
    }
}

