namespace ModelDesignerSharpDX.Models;
public sealed class WorldKeyframeMarkerMenuModel
{
    public WorldPathDefinition Path { get; }
    public IReadOnlyList<WorldPathKeyframe> Frames { get; }
    public WorldPathKeyframe SelectedFrame { get; set; }
    public WorldKeyframeMarkerMenuModel(WorldPathDefinition path, IReadOnlyList<WorldPathKeyframe> frames, WorldPathKeyframe? preferred)
    {
        Path = path;
        Frames = frames;
        SelectedFrame = preferred is not null && frames.Contains(preferred) ? preferred : frames[0];
    }
}
