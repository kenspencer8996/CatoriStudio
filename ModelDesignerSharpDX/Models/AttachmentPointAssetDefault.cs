namespace ModelDesignerSharpDX.Models;

public sealed class AttachmentPointAssetDefault
{
    public int Version { get; set; } = 1;
    public string AssetReference { get; set; } = "";
    public List<AttachmentPointDefinition> Points { get; set; } = new();
}
