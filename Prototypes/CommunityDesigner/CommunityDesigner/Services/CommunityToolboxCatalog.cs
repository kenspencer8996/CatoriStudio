using CommunityDesigner.Models;
namespace CommunityDesigner.Services;
public static class CommunityToolboxCatalog
{
    public static IReadOnlyList<CommunityToolboxItem> Items { get; } = new[]
    {
        new CommunityToolboxItem("Straight street", "Straight", "/Images/straight.png", "Drag a straight street onto the design surface"),
        new CommunityToolboxItem("Curved street", "Curve", "/Images/curve.png", "Drag a curved street onto the design surface"),
        new CommunityToolboxItem("Intersection", "Four-way", "/Images/intersection.png", "Drag a four-way intersection onto the design surface"),
        new CommunityToolboxItem("T-intersection", "T-junction", "/Images/t-junction.png", "Drag a T-intersection onto the design surface"),
        new CommunityToolboxItem("Cul-de-sac", "Cul-de-sac", "/Images/cul-de-sac.png", "Drag a cul-de-sac onto the design surface"),
        new CommunityToolboxItem("Dead end", "Dead end", "/Images/dead-end.png", "Drag a dead-end street onto the design surface"),
        new CommunityToolboxItem("Rectangular block", "Block", "/Images/block.png", "Drag a rectangular street block onto the design surface")
    };
}
