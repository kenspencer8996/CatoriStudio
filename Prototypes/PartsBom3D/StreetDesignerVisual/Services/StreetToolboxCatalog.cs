using StreetDesignerVisual.Models;
namespace StreetDesignerVisual.Services;
public static class StreetToolboxCatalog
{
    public static IReadOnlyList<StreetToolboxItem> Items { get; } = new[]
    {
        new StreetToolboxItem("Straight street", "Straight", "/Images/straight.png", "Drag a straight street onto the design surface"),
        new StreetToolboxItem("Curved street", "Curve", "/Images/curve.png", "Drag a curved street onto the design surface"),
        new StreetToolboxItem("Intersection", "Four-way", "/Images/intersection.png", "Drag a four-way intersection onto the design surface"),
        new StreetToolboxItem("T-intersection", "T-junction", "/Images/t-junction.png", "Drag a T-intersection onto the design surface"),
        new StreetToolboxItem("Cul-de-sac", "Cul-de-sac", "/Images/cul-de-sac.png", "Drag a cul-de-sac onto the design surface"),
        new StreetToolboxItem("Dead end", "Dead end", "/Images/dead-end.png", "Drag a dead-end street onto the design surface"),
        new StreetToolboxItem("Rectangular block", "Block", "/Images/block.png", "Drag a rectangular street block onto the design surface")
    };
}
