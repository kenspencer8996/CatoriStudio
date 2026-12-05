using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
/// <summary>The 3D extension of authored path playback. Position is driven by WPF keyframes.</summary>
public sealed class WorldPathPlayer : Animatable, IDisposable
{
    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(
        nameof(Position), typeof(Point3D), typeof(WorldPathPlayer), new PropertyMetadata(new Point3D(), PositionChanged));
    public Point3D Position => (Point3D)GetValue(PositionProperty);
    private readonly ModelInstanceControl target;
    private readonly WorldPathDefinition path;
    private readonly Point3D[] points;
    private readonly double[] distances;
    private readonly Action<double>? keyframes;
    private AnimationClock? clock;
    private Point3D? previousPosition;
    public bool IsPaused { get; private set; }
    public bool IsActive => clock is not null;
    public double Progress { get; private set; }
    public double PathLength => distances[^1];
    public string PathName => path.Name;
    public event Action? ProgressChanged;
    public WorldPathPlayer(ModelInstanceControl target, WorldPathDefinition path, Action<double>? keyframes)
    {
        this.target = target;
        this.path = path;
        this.keyframes = keyframes;
        points = path.Points.Select(point => point.Position).ToArray();
        if (points.Length < 2)
        {
            throw new ArgumentException("Draw at least two path points before playing.");
        }
        distances = new double[points.Length];
        for (int index = 1; index < points.Length; index++)
        {
            distances[index] = distances[index - 1] + (points[index] - points[index - 1]).Length;
            if (distances[index] <= distances[index - 1])
            {
                throw new ArgumentException("Adjacent path points must be different.");
            }
        }
        if (path.Keyframes.Count > 0 && keyframes is null)
        {
            throw new InvalidOperationException("Configure the shared path keyframe runner before playback.");
        }
    }
    public void Play()
    {
        DisposeClock();
        target.Actions.Reset();
        var animation = new Point3DAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromSeconds(path.Seconds),
            FillBehavior = FillBehavior.HoldEnd
        };
        for (int index = 0; index < points.Length; index++)
        {
            animation.KeyFrames.Add(new LinearPoint3DKeyFrame(points[index], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(path.Seconds * distances[index] / distances[^1]))));
        }
        clock = (AnimationClock)animation.CreateClock(true);
        clock.CurrentTimeInvalidated += TimeChanged;
        clock.Completed += Completed;
        ApplyAnimationClock(PositionProperty, clock);
        Progress = 0;
        previousPosition = null;
        foreach (var observer in target.Children.OfType<CatoriInterfaces.IPathMotionObserver>())
        {
            observer.BeginPathMotion();
        }
        ApplyPose();
        keyframes?.Invoke(0);
        clock.Controller!.Begin();
    }
    private static void PositionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((WorldPathPlayer)sender).ApplyPose();
    }
    private void TimeChanged(object? sender, EventArgs e)
    {
        Progress = Math.Clamp((clock?.CurrentTime?.TotalSeconds ?? 0) / path.Seconds, 0, 1);
        ApplyPose();
        keyframes?.Invoke(Progress * 100);
        ProgressChanged?.Invoke();
    }
    private void Completed(object? sender, EventArgs e)
    {
        Progress = 1;
        ApplyPose();
        keyframes?.Invoke(100);
        ProgressChanged?.Invoke();
    }
    private void ApplyPose()
    {
        int segment = 1;
        double distance = Progress * distances[^1];
        while (segment < points.Length - 1 && distances[segment] <= distance)
        {
            segment++;
        }
        var tangent = points[segment] - points[segment - 1];
        double heading = Math.Atan2(tangent.Y, tangent.X) * 180 / Math.PI;
        double pitch = Math.Atan2(tangent.Z, Math.Sqrt(tangent.X * tangent.X + tangent.Y * tangent.Y)) * 180 / Math.PI;
        if (previousPosition is System.Windows.Media.Media3D.Point3D previous)
        {
            foreach (var observer in target.Children.OfType<CatoriInterfaces.IPathMotionObserver>())
            {
                observer.AdvancePathMotion((Position - previous).Length);
            }
        }
        previousPosition = Position;
        target.ApplyPlaybackPose(Position, path.AlignToPath ? heading : 0, path.AlignToPath ? pitch : 0);
    }
    public void Pause()
    {
        clock?.Controller?.Pause();
        target.Actions.Pause();
        IsPaused = true;
    }
    public void Resume()
    {
        clock?.Controller?.Resume();
        target.Actions.Resume();
        IsPaused = false;
    }
    public void Step(double distance)
    {
        if (!IsPaused || !double.IsFinite(distance) || distance <= 0)
        {
            throw new InvalidOperationException("Pause playback and enter a positive step distance.");
        }
        double progress = Math.Min(1, Progress + distance / PathLength);
        clock?.Controller?.SeekAlignedToLastTick(TimeSpan.FromSeconds(progress * path.Seconds), TimeSeekOrigin.BeginTime);
        Progress = progress;
        ApplyPose();
        keyframes?.Invoke(Progress * 100);
        target.Actions.Pause();
        ProgressChanged?.Invoke();
    }
    public void Dispose()
    {
        DisposeClock();
        target.Actions.Reset();
        target.ApplyTransform();
    }
    private void DisposeClock()
    {
        if (clock is not null)
        {
            clock.CurrentTimeInvalidated -= TimeChanged;
            clock.Completed -= Completed;
            clock.Controller?.Remove();
            clock = null;
            ApplyAnimationClock(PositionProperty, null);
        }
        IsPaused = false;
    }
    protected override Freezable CreateInstanceCore()
    {
        throw new NotSupportedException("A live world path player cannot be cloned.");
    }
}
