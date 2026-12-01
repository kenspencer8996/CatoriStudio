using Catori.Studio.Dev.Data;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace Catori.Studio.Dev.UserControls.Objects
{
    public class LayoutComponentsMetadataHelper
    {
        public static LayoutComponentMetadata? GetLayoutComponentMetadata(SceneGeometryViewModel item)
        {
            if (item == null || string.IsNullOrWhiteSpace(item.MetadataJson))
            {
                return null;
            }
            try
            {
                var properties = SceneControlPropertiesSerializer.Deserialize(item.MetadataJson);
                string metadata = SceneControlPropertiesSerializer.ToMetadataJson(properties);
                return JsonSerializer.Deserialize<LayoutComponentMetadata>(metadata);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
