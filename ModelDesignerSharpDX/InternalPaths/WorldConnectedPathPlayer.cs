using System.Windows;
using CatoriInterfaces;
using CatoriShared.AnimationHelpers;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class WorldConnectedPathPlayer : IDisposable
{
    private readonly ModelWorld world;
    private readonly FrameworkElement context;
    private readonly IReadOnlyList<WorldPathDefinition> paths;
    private readonly Func<WorldPathDefinition, Action<double>>? runnerFactory;
    private readonly HashSet<Guid> actionTargets = new();
    private WorldPathDefinition route;
    private WorldPathPlayer? external;
    private ControlInternalPathSequencePlayer? internalPlayer;
    private bool switching;
    private bool stepping;
    private bool disposed;
    public Guid TravelerId => route.TargetInstanceId;
    public bool IsHeld
    {
        get;
        private set;
    }
    public void Hold()
    {
        IsHeld = true;
        Pause();
    }
    public void ReleaseHold()
    {
        IsHeld = false;
        Resume();
    }
    public WorldPathPlayer? Current => internalPlayer?.CurrentPlayer ?? external;
    public Guid ExecutionId { get; } = Guid.NewGuid();
    public ControlInternalPathPlaybackState State {
        get;
        private set;
    }
    public Exception? LastError {
        get;
        private set;
    }
    public event Action? Changed;
    public event Action<ControlInternalPathLogEntry>? Logged;
    public WorldConnectedPathPlayer(ModelWorld world, FrameworkElement context, IReadOnlyList<WorldPathDefinition> paths, WorldPathDefinition root, Func<WorldPathDefinition, Action<double>>? runnerFactory)
    {
        this.world = world;
        this.context = context;
        this.paths = paths;
        route = root;
        this.runnerFactory = runnerFactory;
        foreach (var path in Chain(root))
        {
            foreach (var frame in path.Keyframes)
            {
                Guid target = frame.TargetInstanceId == Guid.Empty ? path.EffectiveActionTargetInstanceId : frame.TargetInstanceId;
                KeyframeCommands.Validate(world.GetControl(target), KeyframeCommands.Read(frame.Json));
                actionTargets.Add(target);
            }
            if (path.InternalTraversal is { } link)
            {
                actionTargets.Add(link.ControlInstanceId);
                foreach (var frame in link.InheritedKeyframes)
                {
                    actionTargets.Add(frame.TargetInstanceId == Guid.Empty ? path.EffectiveActionTargetInstanceId : frame.TargetInstanceId);
                }
            }
        }
    }
    private IEnumerable<WorldPathDefinition> Chain(WorldPathDefinition start)
    {
        yield return start;
        while (start.InternalTraversal is not null || start.NextPathId is not null)
        {
            var nextId = start.InternalTraversal?.ResumePathId ?? start.NextPathId!.Value;
            start = paths.Single(path => path.PathId == nextId);
            yield return start;
        }
    }
    public void Play()
    {
        actionTargets.Add(route.TargetInstanceId);
        foreach (var id in actionTargets)
        {
            world.GetControl(id).Actions.Reset();
        }
        State = ControlInternalPathPlaybackState.Playing;
        Guard(StartExternal);
    }
    private void StartExternal()
    {
        Action<double> runner;
        if (runnerFactory is not null)
        {
            runner = runnerFactory(route);
        }
        else
        {
            var crossings = new PathKeyframeRunner(route.Keyframes.Select(frame => new PathKeyframeTrigger(frame.PositionPercent, _ =>
            {
                Guard(() => world.GetControl(frame.TargetInstanceId == Guid.Empty ? route.EffectiveActionTargetInstanceId : frame.TargetInstanceId).ExecuteKeyframe(frame.Json));
                return Task.CompletedTask;
            })));
            runner = percent => crossings.Advance(percent, 0, false, context);
        }
        external = new WorldPathPlayer(world.GetControl(route.TargetInstanceId), route, runner) { TargetWorld = world };
        external.ProgressChanged += Tick;
        external.Play(false);
        if (State == ControlInternalPathPlaybackState.Paused)
        {
            external.Pause();
        }
        Changed?.Invoke();
    }
    private void StartInternal()
    {
        var link = route.InternalTraversal!;
        var definition = ControlInternalPathPersistence.Read(link.DefinitionJson);
        internalPlayer = new ControlInternalPathSequencePlayer(world, context, link.ControlInstanceId, route.TargetInstanceId, definition, link.SequenceId, link.InheritedKeyframes, false);
        internalPlayer.ProgressChanged += Tick;
        internalPlayer.Logged += ForwardLog;
        internalPlayer.Play();
        if (State == ControlInternalPathPlaybackState.Paused)
        {
            internalPlayer.Pause();
        }
        Changed?.Invoke();
    }
    private void ForwardLog(ControlInternalPathLogEntry entry)
    {
        Logged?.Invoke(entry);
    }
    private void Tick()
    {
        Changed?.Invoke();
        if (!switching && !stepping && State is ControlInternalPathPlaybackState.Playing or ControlInternalPathPlaybackState.Paused)
        {
            Guard(Transition);
        }
    }
    private void Transition()
    {
        switching = true;
        try
        {
            if (internalPlayer is not null)
            {
                if (internalPlayer.State == ControlInternalPathPlaybackState.Faulted)
                {
                    throw internalPlayer.LastError ?? new InvalidOperationException("Internal path execution failed.");
                }
                if (internalPlayer.State == ControlInternalPathPlaybackState.Completed)
                {
                    var next = paths.Single(path => path.PathId == route.InternalTraversal!.ResumePathId);
                    ReleaseInternal();
                    route = next;
                    StartExternal();
                }
            }
            else if (external?.Progress >= 1)
            {
                if (route.InternalTraversal is null && route.NextPathId is Guid nextId)
                {
                    ReleaseExternal();
                    route = paths.Single(path => path.PathId == nextId);
                    StartExternal();
                }
                else if (route.InternalTraversal is null)
                {
                    State = ControlInternalPathPlaybackState.Completed;
                    Changed?.Invoke();
                }
                else
                {
                    ReleaseExternal();
                    StartInternal();
                }
            }
        }
        finally
        {
            switching = false;
        }
    }
    public void Pause()
    {
        if (State != ControlInternalPathPlaybackState.Playing)
        {
            return;
        }
        State = ControlInternalPathPlaybackState.Paused;
        external?.Pause();
        internalPlayer?.Pause();
        foreach (var id in actionTargets)
        {
            world.GetControl(id).Actions.Pause();
        }
        Changed?.Invoke();
    }
    public void Resume()
    {
        if (IsHeld || State != ControlInternalPathPlaybackState.Paused)
        {
            return;
        }
        State = ControlInternalPathPlaybackState.Playing;
        external?.Resume();
        internalPlayer?.Resume();
        foreach (var id in actionTargets)
        {
            world.GetControl(id).Actions.Resume();
        }
        Changed?.Invoke();
    }
    public void AdvanceTime(double seconds)
    {
        if (State != ControlInternalPathPlaybackState.Paused || !double.IsFinite(seconds) || seconds <= 0)
        {
            throw new InvalidOperationException("Pause playback and enter a positive time step.");
        }
        Guard(() =>
        {
            while (seconds > .0000001 && State == ControlInternalPathPlaybackState.Paused && !IsHeld)
            {
                double remaining = internalPlayer?.RemainingSeconds ?? route.Seconds * (1 - (external?.Progress ?? 0));
                double increment = Math.Min(remaining, seconds);
                stepping = true;
                try
                {
                    if (increment > .0000001)
                    {
                        if (internalPlayer is not null)
                        {
                            internalPlayer.AdvanceTime(increment);
                        }
                        else
                        {
                            external!.AdvanceTime(increment);
                        }
                    }
                }
                finally
                {
                    stepping = false;
                }
                seconds -= increment;
                Transition();
            }
        });
    }
    public void Step(double distance)
    {
        if (Current is not { } current || !double.IsFinite(distance) || distance <= 0)
        {
            throw new ArgumentException("Enter a positive distance.");
        }
        AdvanceTime(current.PathLength <= .000001 ? distance : distance / current.PathLength * current.Seconds);
    }
    private void Guard(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            LastError = error;
            State = ControlInternalPathPlaybackState.Faulted;
            external?.Pause();
            internalPlayer?.Pause();
            Changed?.Invoke();
        }
    }
    private void ReleaseExternal()
    {
        if (external is not null)
        {
            external.ProgressChanged -= Tick;
            external.Dispose(false);
            external = null;
        }
    }
    private void ReleaseInternal()
    {
        if (internalPlayer is not null)
        {
            internalPlayer.ProgressChanged -= Tick;
            internalPlayer.Logged -= ForwardLog;
            internalPlayer.Dispose();
            internalPlayer = null;
        }
    }
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }
        disposed = true;
        ReleaseExternal();
        ReleaseInternal();
        foreach (var id in actionTargets.Where(id => world.Items.Any(item => item.InstanceId == id)))
        {
            world.GetControl(id).Actions.Reset();
        }
        if (world.Items.Any(item => item.InstanceId == route.TargetInstanceId))
        {
            world.GetControl(route.TargetInstanceId).ApplyTransform();
        }
        State = ControlInternalPathPlaybackState.Stopped;
    }
}


