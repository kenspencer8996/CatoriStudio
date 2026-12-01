namespace Catori.Studio.Dev.Data.Data;

public sealed class StudioViewComponentModel
{
    public long StudioLayoutComponentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ImagePath { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double InitialWidth { get; set; } = 100;
    public double InitialHeight { get; set; } = 100;
    public string ComponentKind { get; set; } = "Image";
    public string DefinitionPath { get; set; } = string.Empty;
    public string SizeText => $"{InitialWidth:0.#} × {InitialHeight:0.#}";
}
