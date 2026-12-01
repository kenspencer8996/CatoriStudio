using CatoriApp.Game.Objects.AnimationOnPath;
using System;
using System.Collections.Generic;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Objects
{
    public class UIHelper
    {
        public static readonly string StartImageViewName = "StartImage";
        public static readonly string StartImageButtonAreaItemName = "ViewButtonPlacementArea";

        public static bool IsPlayablePath(SceneGeometryViewModel item)
        {
            string itemType = item.ItemType?.Trim() ?? string.Empty;
            bool isPath = itemType.Equals("Path", StringComparison.OrdinalIgnoreCase)
                || itemType.Equals("PLine", StringComparison.OrdinalIgnoreCase)
                || itemType.Equals("Polyline", StringComparison.OrdinalIgnoreCase)
                || itemType.Equals("Line", StringComparison.OrdinalIgnoreCase);
            bool isRamp = (item.ItemName?.Contains("ramp", StringComparison.OrdinalIgnoreCase) ?? false)
                || (item.MajorItemType?.Contains("ramp", StringComparison.OrdinalIgnoreCase) ?? false);
            return (isPath || isRamp) && !IsEmptyPathData(item.ItemDataJson);
        }
        public static bool IsEmptyPathData(string? pathData)
        {
            if (string.IsNullOrWhiteSpace(pathData)) return true;
            string value = pathData.Trim();
            if (LayoutItemPathSetSerializer.IsPathSet(value))
                return LayoutItemPathSetSerializer.Parse(value).Paths.All(path => string.IsNullOrWhiteSpace(path.WpfPath));
            return value.Equals("[]", StringComparison.Ordinal)
                || value.Equals("null", StringComparison.OrdinalIgnoreCase);
        }
    }
}
