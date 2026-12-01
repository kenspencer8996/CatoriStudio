using System.Globalization;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class LayoutControlRotationGenerator
{
    public static void Apply(XElement control, double angle)
    {
        if (angle == 0)
        {
            return;
        }
        if (!double.IsFinite(angle))
        {
            throw new ArgumentException("Control rotation must be finite.");
        }
        double radians = (angle % 360) * Math.PI / 180;
        double cosine = Math.Cos(radians);
        double sine = Math.Sin(radians);
        string matrix = string.Join(",", new[] { cosine, sine, -sine, cosine, 0, 0 }
            .Select(value => value.ToString("R", CultureInfo.InvariantCulture)));
        control.SetAttributeValue("RenderTransformOrigin", "0.5,0.5");
        control.SetAttributeValue("RenderTransform", matrix);
    }
}
