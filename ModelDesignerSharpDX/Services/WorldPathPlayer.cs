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
    private readonly IWorldPathCoordinateSpace? coordinateSpace;
    private ModelInstanceControl target;
    public ModelWorld? TargetWorld { get; set; }
    private readonly WorldPathDefinition path;
    private readonly Point3D[] points;
    private readonly double[] distances;
    private readonly Action<double>? keyframes;
    private AnimationClock? clock;
    private Point3D? previousPosition;
    public bool IsPaused { get; private set; }
    public bool IsActive => clock is not null;
    public double Progress { get; private set; }
    public double Seconds => path.Seconds;
    public double PathLength => distances[^1];
    public string PathName => path.Name;
    public Guid TargetInstanceId => path.TargetInstanceId;
    public Guid PathId => path.PathId;
    public event Action? ProgressChanged;
    public WorldPathPlayer(ModelInstanceControl target, WorldPathDefinition path, Action<double>? keyframes)
        : this(target, path, keyframes, null)
    {
    }
    public WorldPathPlayer(ModelInstanceControl target, WorldPathDefinition path, Action<double>? keyframes, IWorldPathCoordinateSpace? coordinateSpace)
    {
        this.coordinateSpace = coordinateSpace;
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
            //if (!path.IsPause && distances[index] <= distances[index - 1])
            //{
            //    throw new ArgumentException("Adjacent path points must be different.");
            //}
        }
        if (path.IsPause && (points.Any(point => (point - points[0]).Length > .000001)
            || !double.IsFinite(path.PauseDirectionX + path.PauseDirectionY + path.PauseDirectionZ)
            || new Vector3D(path.PauseDirectionX, path.PauseDirectionY, path.PauseDirectionZ).Length == 0))
        {
            throw new ArgumentException("A pause must retain one position and a valid inherited direction.");
        }
        if (path.Keyframes.Count > 0 && keyframes is null)
        {
            throw new InvalidOperationException("Configure the shared path keyframe runner before playback.");
        }
        if (coordinateSpace is not null)
        {
            coordinateSpace.Changed += CoordinateFrameChanged;
        }
    }
    public void Play()
    {
        Play(true);
    }
    public void Play(bool resetActions)
    {
        DisposeClock();
        if (resetActions)
        {
            target.Actions.Reset();
        }
        var animation = new Point3DAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromSeconds(path.Seconds),
            FillBehavior = FillBehavior.HoldEnd
        };
        for (int index = 0; index < points.Length; index++)
        {
            animation.KeyFrames.Add(new LinearPoint3DKeyFrame(points[index], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(path.Seconds * (path.IsPause ? (double)index / (points.Length - 1) : distances[index] / distances[^1])))));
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
        if (TargetWorld is not null)
        {
            var resolved = TargetWorld.GetControl(target.Definition.InstanceId);
            if (!ReferenceEquals(resolved, target))
            {
                target = resolved;
                previousPosition = null;
                foreach (var observer in target.Children.OfType<CatoriInterfaces.IPathMotionObserver>())
                {
                    observer.BeginPathMotion();
                }
            }
        }
        int segment = 1;
        double distance = Progress * distances[^1];
        while (segment < points.Length - 1 && distances[segment] <= distance)
        {
            segment++;
        }
        var tangent = path.IsPause ? new Vector3D(path.PauseDirectionX, path.PauseDirectionY, path.PauseDirectionZ) : points[segment] - points[segment - 1];
        var position = Position;
        var observedPosition = Position;
        if (coordinateSpace is not null || !target.AttachmentFrame.IsIdentity)
        {
            var frame = coordinateSpace?.Transform ?? Matrix3D.Identity;
            observedPosition = frame.Transform(Position);
            var attachment = target.AttachmentFrame;
            if (!attachment.HasInverse)
            {
                throw new InvalidOperationException("The traveler's attachment frame must be invertible.");
            }
            attachment.Invert();
            frame.Append(attachment);
            position = frame.Transform(Position);
            tangent = frame.Transform(tangent);
        }
        double heading = Math.Atan2(tangent.Y, tangent.X) * 180 / Math.PI;
        double pitch = Math.Atan2(tangent.Z, Math.Sqrt(tangent.X * tangent.X + tangent.Y * tangent.Y)) * 180 / Math.PI;
        if (previousPosition is System.Windows.Media.Media3D.Point3D previous)
        {
            foreach (var observer in target.Children.OfType<CatoriInterfaces.IPathMotionObserver>())
            {
                observer.AdvancePathMotion((observedPosition - previous).Length);
            }
        }
        previousPosition = observedPosition;
        target.ApplyPlaybackPose(position, path.AlignToPath ? heading : 0, path.AlignToPath ? pitch : 0);
    }
    private void CoordinateFrameChanged()
    {
        if (clock is not null)
        {
            ApplyPose();
            ProgressChanged?.Invoke();
        }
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
        if (path.IsPause)
        {
            throw new InvalidOperationException("Use a time step to advance a pause.");
        }
        double progress = Math.Min(1, Progress + distance / PathLength);
        clock?.Controller?.SeekAlignedToLastTick(TimeSpan.FromSeconds(progress * path.Seconds), TimeSeekOrigin.BeginTime);
        Progress = progress;
        ApplyPose();
        keyframes?.Invoke(Progress * 100);
        target.Actions.Pause();
        ProgressChanged?.Invoke();
    }
    public void AdvanceTime(double seconds)
    {
        if (!IsPaused || clock is null || !double.IsFinite(seconds) || seconds <= 0)
        {
            throw new InvalidOperationException("Pause playback and enter a positive time step.");
        }
        double progress = Math.Min(1, Progress + seconds / path.Seconds);
        clock.Controller?.SeekAlignedToLastTick(TimeSpan.FromSeconds(progress * path.Seconds), TimeSeekOrigin.BeginTime);
        Progress = progress;
        ApplyPose();
        keyframes?.Invoke(Progress * 100);
        target.Actions.Pause();
        ProgressChanged?.Invoke();
    }
    public void Dispose()
    {
        Dispose(true);
    }
    public void Dispose(bool restoreTarget)
    {
        DisposeClock();
        if (coordinateSpace is not null)
        {
            coordinateSpace.Changed -= CoordinateFrameChanged;
        }
        if (restoreTarget)
        {
            target.Actions.Reset();
            target.ApplyTransform();
        }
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
