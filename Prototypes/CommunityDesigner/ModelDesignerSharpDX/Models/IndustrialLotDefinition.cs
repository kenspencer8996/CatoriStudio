namespace ModelDesignerSharpDX.Models;
public sealed class IndustrialLotDefinition
{
    public double Width { get; set; } = 50;
    public double Depth { get; set; } = 100;
    public string Color { get; set; } = "#B39B72";
    public Guid FrontageStreetInstanceId { get; set; }
    public string FrontageRoadName { get; set; } = "";
}
