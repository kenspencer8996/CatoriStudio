using System.Windows.Media.Imaging;
namespace Catori.Studio.Dev.Views.VisualDesigners;
public sealed class OutfitBuilderTemplate
{
    public required string DefinitionPath { get; init; }
    public required AvatarProject Project { get; init; }
    public required BitmapSource Preview { get; init; }
    public required IReadOnlyList<OutfitBuilderPart> Parts { get; init; }
    public int Width => Preview.PixelWidth;
    public int Height => Preview.PixelHeight;
}
