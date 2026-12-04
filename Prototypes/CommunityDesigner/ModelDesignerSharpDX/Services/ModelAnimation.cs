using System.Diagnostics;
using System.Windows.Media;
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Animations;

namespace ModelDesignerSharpDX.Services;

public sealed class ModelAnimation : IDisposable
{
    private readonly IAnimationUpdater updater;
    private readonly Stopwatch clock = new();
    private readonly float startTime;
    private bool disposed;

    public bool IsPlaying { get; private set; }
    public string Name => updater.Name;
    public double Duration => updater.EndTime - startTime;
    public double Position => Duration > 0 ? clock.Elapsed.TotalSeconds % Duration : 0;

    public ModelAnimation(ImportedGlbModel model, string? animationName = null)
    {
        var updaters = model.Scene.Animations?.CreateAnimationUpdaters();
        updater = (animationName is null ? updaters?.Values.FirstOrDefault() : updaters?.GetValueOrDefault(animationName))
            ?? throw new InvalidOperationException("The loaded model has no playable animation.");
        // Some GLBs declare zero start but have their first authored keys at frame 1.
        startTime = Math.Max(updater.StartTime, model.Scene.Animations!
            .Where(clip => clip.Name == updater.Name)
            .SelectMany(clip => clip.NodeAnimationCollection)
            .Where(node => node.KeyFrames.Count > 0)
            .Select(node => node.KeyFrames[0].Time)
            .DefaultIfEmpty(updater.StartTime)
            .Min());
        if (!double.IsFinite(Duration) || Duration <= 0)
        {
            throw new InvalidOperationException("The animation has no positive duration.");
        }
        updater.RepeatMode = AnimationRepeatMode.Loop;
    }

    public void Play()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (IsPlaying)
        {
            return;
        }
        if (clock.ElapsedTicks == 0)
        {
            ApplyFirstFrame();
        }
        IsPlaying = true;
        clock.Start();
        CompositionTarget.Rendering += OnRendering;
    }

    public void Pause()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        clock.Stop();
        CompositionTarget.Rendering -= OnRendering;
        IsPlaying = false;
    }

    public void Stop()
    {
        Pause();
        clock.Reset();
        ApplyFirstFrame();
    }

    private void ApplyFirstFrame()
    {
        updater.Reset();
        updater.Update(startTime, 1);
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        // Updater expects seconds when frequency is 1; wrap time to avoid long-run float drift.
        updater.Update((float)(startTime + Position), 1);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        clock.Stop();
        CompositionTarget.Rendering -= OnRendering;
        IsPlaying = false;
        disposed = true;
    }
}


