namespace ViewDesignerTool.Services;

public sealed class MasterPlaceableItemsImportResult
{
    public int Added { get; set; }
    public int Skipped { get; set; }
    public List<string> Errors { get; } = new();
}
