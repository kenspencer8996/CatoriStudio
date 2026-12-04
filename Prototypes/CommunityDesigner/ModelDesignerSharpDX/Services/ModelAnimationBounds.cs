using System.Windows.Media.Media3D;
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Animations;

namespace ModelDesignerSharpDX.Services;

public static class ModelAnimationBounds
{
    public static Rect3D Measure(ImportedGlbModel model, IEffectsManager effects, IRenderHost host, string? animationName = null)
    {
        var updaters = model.Scene.Animations!.CreateAnimationUpdaters();
        var updater = animationName is null ? updaters.Values.First() : updaters[animationName];
        var keyTimes = model.Scene.Animations!
            .Where(clip => clip.Name == updater.Name)
            .SelectMany(clip => clip.NodeAnimationCollection)
            .SelectMany(node => node.KeyFrames)
            .Select(frame => frame.Time)
            .Distinct()
            .Order()
            .ToArray();
        float start = keyTimes.Length == 0 ? updater.StartTime : Math.Max(updater.StartTime, keyTimes[0]);
        var bounds = Rect3D.Empty;
        updater.RepeatMode = AnimationRepeatMode.PlayOnceHold;
        host.UpdateAndRender();
        updater.Reset();
        // Sample the authored poses and their interpolated midpoints through the native GPU pipeline.
        var sampleTimes = keyTimes.Concat(keyTimes.Zip(keyTimes.Skip(1), (left, right) => (left + right) / 2))
            .Append(start)
            .Append(updater.EndTime)
            .Where(time => time >= start && time <= updater.EndTime)
            .Distinct()
            .Order();
        try
        {
            foreach (float time in sampleTimes)
            {
                updater.Update(time, 1);
                host.UpdateAndRender();
                bounds.Union(SkinnedSceneBounds.Measure(model, effects));
            }
        }
        finally
        {
            updater.Reset();
            updater.Update(start, 1);
            host.UpdateAndRender();
        }
        return bounds;
    }
}


