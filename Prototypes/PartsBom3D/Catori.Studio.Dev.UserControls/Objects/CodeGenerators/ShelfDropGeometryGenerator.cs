using System.Globalization;
using System.Xml.Linq;
using ViewDesignerUserControls.ViewModels;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class ShelfDropGeometryGenerator
{
    public static string Render(IEnumerable<SceneGeometryViewModel> shelves)
    {
        var group = new XElement("GeometryGroup", new XAttribute("FillRule", "Nonzero"));
        foreach (var shelf in shelves.Where(item => item.MajorItemType is "Shelf" or "Table" or "Rack"))
        {
            if (shelf.CurrentPoints.Count >= 3)
            {
                string points = string.Join(" L ", shelf.CurrentPoints.OrderBy(point => point.PointIndex)
                    .Select(point => Number(point.X) + "," + Number(point.Y)));
                group.Add(new XElement("PathGeometry", new XAttribute("Figures", "M " + points + " Z")));
            }
            else if (shelf.Width > 0 && shelf.Height > 0)
            {
                group.Add(new XElement("RectangleGeometry", new XAttribute("Rect",
                    string.Join(",", new[] { shelf.X, shelf.Y, shelf.Width, shelf.Height }.Select(Number)))));
            }
        }
        return group.HasElements ? "<ctrls:ItemSceneSurface.ShelfDropGeometry>" + Environment.NewLine
            + group.ToString() + Environment.NewLine + "</ctrls:ItemSceneSurface.ShelfDropGeometry>" : "";
    }

    private static string Number(double value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
