using CatoriInterfaces;
using ModelDesignerSharpDX.Controls;
namespace ModelDesignerSharpDX.Services;
public sealed class WorldModelActions : IDisposable
{
    private readonly ModelInstanceControl target;
    public bool? VisibilityOverride => target.ActionVisibility;
    public WorldModelActions(ModelInstanceControl target)
    {
        this.target = target;
    }
    public void Execute(string action, double angle, double seconds)
    {
        target.ExecuteKeyframe(KeyframeCommands.Pack(action, angle, seconds));
    }
    public void Pause()
    {
        foreach (var playback in target.Children.OfType<IKeyframePlayback>())
        {
            playback.PauseKeyframes();
        }
    }
    public void Resume()
    {
        foreach (var playback in target.Children.OfType<IKeyframePlayback>())
        {
            playback.ResumeKeyframes();
        }
    }
    public void Reset()
    {
        target.ResetActionVisibility();
        foreach (var playback in target.Children.OfType<IKeyframePlayback>())
        {
            playback.ResetKeyframes();
        }
    }
    public void Dispose()
    {
        Reset();
    }
}
