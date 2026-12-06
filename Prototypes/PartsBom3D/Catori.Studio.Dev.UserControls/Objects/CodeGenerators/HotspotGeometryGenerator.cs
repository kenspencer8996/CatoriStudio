using System.Globalization;
using System.Xml.Linq;
using Catori.Studio.Dev.Data;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class HotspotGeometryGenerator
{
    public static string Prepare(string xaml, SceneGeometryViewModel item)
    {
        if (!string.Equals(item.MajorItemType, "Hotspot", StringComparison.OrdinalIgnoreCase))
        {
            return xaml;
        }
        var properties = SceneControlPropertiesSerializer.Deserialize(item.MetadataJson);
        var wrapper = XElement.Parse("<Canvas xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" + xaml + "</Canvas>");
        var shape = wrapper.Elements().Single();
        shape.SetAttributeValue("Cursor", "Hand");
        shape.SetAttributeValue("IsHitTestVisible", "True");
        shape.SetAttributeValue("Panel.ZIndex", Math.Max(3000, item.ZIndex).ToString(CultureInfo.InvariantCulture));
        shape.SetAttributeValue("ToolTip", properties.GetProperty("ToolTip") ?? string.Empty);
        string? image = properties.GetProperty("ImagePath");
        if (!string.IsNullOrWhiteSpace(image))
        {
            shape.Attribute("Fill")?.Remove();
            var fill = new XElement(shape.Name.Namespace + (shape.Name.LocalName + ".Fill"));
            fill.Add(new XElement(shape.Name.Namespace + "ImageBrush",
                new XAttribute("ImageSource", image), new XAttribute("Stretch", "Uniform")));
            shape.Add(fill);
        }
        return shape.ToString();
    }
}
