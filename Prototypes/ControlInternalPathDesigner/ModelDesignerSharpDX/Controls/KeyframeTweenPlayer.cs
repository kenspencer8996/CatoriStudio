using System.Diagnostics;
using System.Windows.Threading;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.Controls;
public sealed class KeyframeTweenPlayer
{
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch clock = new();
    private readonly Dictionary<string, WorldModelActionTween> tweens = new();
    private double previous;
    private double remaining;
    private bool paused;
    public bool Continuous
    {
        get;
        set;
    }
    public event Action<double>? Stepped;
    public KeyframeTweenPlayer()
    {
        timer.Tick += Tick;
    }
    public void Animate(string channel, double start, double end, double seconds, Action<double> apply)
    {
        tweens.Remove(channel);
        if (seconds == 0)
        {
            apply(end);
            return;
        }
        tweens[channel] = new WorldModelActionTween { Start = start, End = end, Duration = seconds, Apply = apply };
        Run();
    }
    public void Run(double seconds = 0)
    {
        remaining = Math.Max(remaining, seconds);
        if (!paused && !timer.IsEnabled)
        {
            clock.Restart();
            previous = 0;
            timer.Start();
        }
    }
    private void Tick(object? sender, EventArgs e)
    {
        double now = clock.Elapsed.TotalSeconds;
        double delta = Math.Max(0, now - previous);
        previous = now;
        foreach (var pair in tweens.ToArray())
        {
            var tween = pair.Value;
            tween.Elapsed += delta;
            double fraction = Math.Clamp(tween.Elapsed / tween.Duration, 0, 1);
            tween.Apply(tween.Start + (tween.End - tween.Start) * fraction);
            if (fraction >= 1)
            {
                tweens.Remove(pair.Key);
            }
        }
        Stepped?.Invoke(delta);
        remaining = Math.Max(0, remaining - delta);
        if (tweens.Count == 0 && !Continuous && remaining == 0)
        {
            timer.Stop();
        }
    }
    public void Pause()
    {
        paused = true;
        timer.Stop();
    }
    public void Resume()
    {
        paused = false;
        if (Continuous || remaining > 0 || tweens.Count > 0)
        {
            Run();
        }
    }
    public void Reset()
    {
        timer.Stop();
        tweens.Clear();
        Continuous = false;
        remaining = 0;
        paused = false;
    }
}
