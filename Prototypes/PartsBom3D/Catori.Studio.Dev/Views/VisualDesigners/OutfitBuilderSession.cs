namespace Catori.Studio.Dev.Views.VisualDesigners;

public sealed class OutfitBuilderSession
{
    public string TemplatePath { get; set; } = "";
    public string DressedImagePath { get; set; } = "";
    public string? WorkingProjectPath { get; set; }
    public string PackageId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Slot { get; set; } = "";
    public double Scale { get; set; } = 1;
    public double X { get; set; }
    public double Y { get; set; }
    public string OutlineColor { get; set; } = "Black";
    public double TemplateOpacity { get; set; } = .35;
    public double DressedOpacity { get; set; } = .75;
    public string? SelectedPart { get; set; }
    public Dictionary<string, AvatarPartDefinition> Regions { get; set; } = [];
    public string[] IncludedParts { get; set; } = [];
}
