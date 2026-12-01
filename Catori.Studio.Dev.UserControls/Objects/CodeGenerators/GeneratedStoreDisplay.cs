using System.Globalization;
using System.Security;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class GeneratedStoreDisplay
{
    public static string Render(XElement control, Func<XElement, string> renderControl)
    {
        string type = control.Name.LocalName;
        if (type is "PersonItemUC" or "GarmentDisplayUC")
        {
            string fragment = renderControl(control);
            return fragment[..fragment.LastIndexOf("/>", StringComparison.Ordinal)] + ">\n"
                + $"<ctrls:{type}.Resources>\n<ResourceDictionary>\n<Style TargetType=\"TextBlock\">\n"
                + "<Setter Property=\"Visibility\" Value=\"Collapsed\" />\n</Style>\n</ResourceDictionary>\n"
                + $"</ctrls:{type}.Resources>\n</ctrls:{type}>";
        }
        if (type != "ClothesTreeUC")
        {
            return renderControl(control);
        }
        var content = new XElement(control);
        string name = (string?)control.Attribute("Name") ?? "GeneratedWardrobe";
        string hostAttributes = string.Join(" ", control.Attributes()
            .Where(attribute => attribute.Name.LocalName is "Canvas.Left" or "Canvas.Top" or "Width" or "Height" or "Visibility")
            .Select(attribute => attribute.Name.LocalName + "=\"" + Escape(attribute.Value) + "\""));
        foreach (string attribute in new[] { "Canvas.Left", "Canvas.Top", "Panel.ZIndex", "Visibility" })
        {
            content.Attribute(attribute)?.Remove();
        }
        if (double.TryParse((string?)content.Attribute("Height"), CultureInfo.InvariantCulture, out double height))
        {
            content.SetAttributeValue("Height", Math.Max(280, height - 30).ToString("R", CultureInfo.InvariantCulture));
        }
        return $"<Grid x:Name=\"{Escape(name)}Host\" {hostAttributes}>\n"
            + "<Grid.Style>\n<Style TargetType=\"Grid\">\n"
            + $"<Setter Property=\"Panel.ZIndex\" Value=\"{Escape((string?)control.Attribute("Panel.ZIndex") ?? "0")}\" />\n"
            + $"<Style.Triggers>\n<DataTrigger Binding=\"{{Binding IsExpanded, ElementName={Escape(name)}Toggle}}\" Value=\"True\">\n"
            + "<Setter Property=\"Panel.ZIndex\" Value=\"99999\" />\n</DataTrigger>\n</Style.Triggers>\n</Style>\n</Grid.Style>\n"
            + $"<Expander x:Name=\"{Escape(name)}Toggle\" Header=\"Wardrobe\" IsExpanded=\"False\" HorizontalAlignment=\"Left\" VerticalAlignment=\"Top\" Foreground=\"White\">\n"
            + renderControl(content) + "\n</Expander>\n</Grid>";
    }

    private static string Escape(string value)
    {
        return SecurityElement.Escape(value) ?? "";
    }
}
