using System.Collections.ObjectModel;
using System.Windows;
using CatoriInterfaces;
using CatoriShared.AnimationHelpers;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ModelDesignerSharpDX.InternalPaths;
public sealed class ControlInternalPathSequencePlayer : IDisposable
{
    private readonly ModelWorld world;
    private readonly FrameworkElement context;
    private readonly Guid ownerId;
    private readonly Guid travelerId;
    private readonly bool manageTraveler;
    private readonly ControlInternalPathDefinition definition;
    private readonly ControlInternalPathSequence sequence;
    private readonly IReadOnlyList<ControlInternalPathStepPlan> plan;
    private readonly ControlInternalPathEventProcessor processor;
    private readonly ObservableCollection<ControlInternalPathLogEntry> log = new();
    private ControlInternalPathCoordinateSpace? coordinateSpace;
    private WorldPathPlayer? current;
    private int index;
    private bool advancing;
    private bool stepping;
    private bool disposed;
    private bool cleanupQueued;
    public WorldPathPlayer? CurrentPlayer => current;
    public event Action<ControlInternalPathLogEntry>? Logged;
    public Guid ExecutionId {
        get;
        private set;
    }
    public ControlInternalPathPlaybackState State {
        get;
        private set;
    }
    public ControlInternalPathStepPlan? CurrentStep => index >= 0 && index < plan.Count ? plan[index] : null;
    public double TotalSeconds => plan.Sum(step => step.Path.Seconds);
    public double ElapsedSeconds {
        get;
        private set;
    }
    public double RemainingSeconds => Math.Max(0, TotalSeconds - ElapsedSeconds);
    public Exception? LastError {
        get;
        private set;
    }
    public ReadOnlyObservableCollection<ControlInternalPathLogEntry> Log { get; }
    public event Action? ProgressChanged;
    public event Action<ControlInternalPathEvent>? EventReported;
    public ControlInternalPathSequencePlayer(ModelWorld world, FrameworkElement context, Guid ownerId, Guid travelerId, ControlInternalPathDefinition definition, Guid sequenceId, IEnumerable<WorldPathKeyframe>? inheritedKeyframes = null, bool manageTraveler = true)
    {
        if (ownerId == travelerId)
        {
            throw new ArgumentException("Use a separate object to travel through the control.");
        }
        this.world = world;
        this.context = context;
        this.ownerId = ownerId;
        this.travelerId = travelerId;
        this.manageTraveler = manageTraveler;
        this.definition = ControlInternalPathDocument.Clone(definition);
        sequence = this.definition.Sequences.Single(item => item.SequenceId == sequenceId);
        plan = ControlInternalPathCompiler.Compile(this.definition, sequenceId, ownerId, travelerId);
        ControlInternalPathInheritedKeyframes.Apply(plan, inheritedKeyframes ?? Array.Empty<WorldPathKeyframe>(), travelerId);
        _ = world.GetControl(travelerId);
        ControlInternalPathActionValidation.Validate(world, ownerId, sequence, plan);
        processor = new ControlInternalPathEventProcessor(world);
        processor.Logged += entry =>
        {
            log.Add(entry);
            Logged?.Invoke(entry);
        };
        processor.Reported += entry => EventReported?.Invoke(entry);
        processor.ActionExecuted += target =>
        {
            if (State == ControlInternalPathPlaybackState.Paused)
            {
                world.GetControl(target).Actions.Pause();
            }
        };
        Log = new ReadOnlyObservableCollection<ControlInternalPathLogEntry>(log);
        world.Removing += Stop;
    }
    public void Play()
    {
        if (State == ControlInternalPathPlaybackState.Paused)
        {
            Resume();
            return;
        }
        Restart();
    }
    public void Restart()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(nameof(ControlInternalPathSequencePlayer));
        }
        Release();
        if (world.Items.Any(item => item.InstanceId == ownerId))
        {
            world.GetControl(ownerId).Actions.Reset();
        }
        if (manageTraveler)
        {
            world.GetControl(travelerId).Actions.Reset();
        }
        log.Clear();
        LastError = null;
        ExecutionId = Guid.NewGuid();
        ElapsedSeconds = 0;
        index = 0;
        State = ControlInternalPathPlaybackState.Playing;
        coordinateSpace = new ControlInternalPathCoordinateSpace(world, ownerId, definition);
        Guard(() =>
        {
            Raise(ControlInternalPathEventKind.SequenceStarted, false);
            StartStep();
        });
    }
    private void StartStep()
    {
        var step = plan[index];
        var runner = new PathKeyframeRunner(step.Path.Keyframes.Select(frame => new PathKeyframeTrigger(frame.PositionPercent, _ =>
        {
            ElapsedSeconds = step.StartSeconds + frame.PositionPercent / 100 * step.Path.Seconds;
            Guard(() => processor.Execute(frame.TargetInstanceId == Guid.Empty ? ownerId : frame.TargetInstanceId, frame.Json, Event(ControlInternalPathEventKind.StepEntered, true)));
            return Task.CompletedTask;
        })));
        current = new WorldPathPlayer(world.GetControl(travelerId), step.Path, percent => runner.Advance(percent, 0, false, context), coordinateSpace) { TargetWorld = world };
        current.ProgressChanged += Tick;
        Raise(ControlInternalPathEventKind.StepEntered, true);
        if (step.Kind == ControlInternalPathStepKind.Pause)
        {
            Raise(ControlInternalPathEventKind.PauseStarted, true);
        }
        if (State == ControlInternalPathPlaybackState.Faulted)
        {
            return;
        }
        current.Play(false);
        if (State == ControlInternalPathPlaybackState.Paused)
        {
            current.Pause();
        }
        ProgressChanged?.Invoke();
    }
    private void Tick()
    {
        if (current is null || State is not (ControlInternalPathPlaybackState.Playing or ControlInternalPathPlaybackState.Paused))
        {
            return;
        }
        ElapsedSeconds = plan[index].StartSeconds + current.Progress * plan[index].Path.Seconds;
        ProgressChanged?.Invoke();
        if (current.Progress >= 1 && !advancing && !stepping)
        {
            Guard(CompleteStep);
        }
    }
    private void CompleteStep()
    {
        advancing = true;
        try
        {
            if (plan[index].Kind == ControlInternalPathStepKind.Pause)
            {
                Raise(ControlInternalPathEventKind.PauseCompleted, true);
            }
            Raise(ControlInternalPathEventKind.StepExited, true);
            if (index == plan.Count - 1)
            {
                State = ControlInternalPathPlaybackState.Completed;
                ElapsedSeconds = TotalSeconds;
                Raise(ControlInternalPathEventKind.SequenceCompleted, false);
                ProgressChanged?.Invoke();
                return;
            }
            ReleaseCurrent();
            index++;
            StartStep();
        }
        finally
        {
            advancing = false;
        }
    }
    public void Pause()
    {
        if (State != ControlInternalPathPlaybackState.Playing)
        {
            return;
        }
        State = ControlInternalPathPlaybackState.Paused;
        current?.Pause();
        world.GetControl(ownerId).Actions.Pause();
        ProgressChanged?.Invoke();
    }
    public void Resume()
    {
        if (State != ControlInternalPathPlaybackState.Paused)
        {
            return;
        }
        State = ControlInternalPathPlaybackState.Playing;
        current?.Resume();
        world.GetControl(ownerId).Actions.Resume();
        ProgressChanged?.Invoke();
    }
    public void AdvanceTime(double seconds)
    {
        if (State != ControlInternalPathPlaybackState.Paused || !double.IsFinite(seconds) || seconds <= 0)
        {
            throw new InvalidOperationException("Pause the sequence and enter a positive time step.");
        }
        Guard(() =>
        {
            while (seconds > .0000001 && State == ControlInternalPathPlaybackState.Paused && current is not null)
            {
                double remaining = plan[index].Path.Seconds * (1 - current.Progress);
                double increment = Math.Min(seconds, remaining);
                if (increment <= .0000001)
                {
                    CompleteStep();
                    continue;
                }
                stepping = true;
                try
                {
                    current.AdvanceTime(increment);
                }
                finally
                {
                    stepping = false;
                }
                if (State == ControlInternalPathPlaybackState.Paused && current.Progress >= 1)
                {
                    CompleteStep();
                }
                seconds -= increment;
            }
        });
    }
    private ControlInternalPathEvent Event(ControlInternalPathEventKind kind, bool step)
    {
        return new ControlInternalPathEvent(ExecutionId, ownerId, sequence.SequenceId, step ? plan[index].StepId : Guid.Empty, travelerId, kind, ElapsedSeconds);
    }
    private void Raise(ControlInternalPathEventKind kind, bool step)
    {
        processor.Raise(Event(kind, step), step ? sequence.Steps.Single(item => item.StepId == plan[index].StepId).Events : sequence.Events);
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
            processor.Write(Event(ControlInternalPathEventKind.StepEntered, CurrentStep is not null), "ERROR: " + error.Message, false);
            if (!cleanupQueued)
            {
                cleanupQueued = true;
                Guid failedExecution = ExecutionId;
                context.Dispatcher.BeginInvoke(() =>
                {
                    cleanupQueued = false;
                    if (ExecutionId == failedExecution && State == ControlInternalPathPlaybackState.Faulted)
                    {
                        Release();
                    }
                    ProgressChanged?.Invoke();
                });
            }
        }
    }
    public void Stop()
    {
        Release();
        if (world.Items.Any(item => item.InstanceId == ownerId))
        {
            world.GetControl(ownerId).Actions.Reset();
        }
        if (manageTraveler && world.Items.Any(item => item.InstanceId == travelerId))
        {
            world.GetControl(travelerId).Actions.Reset();
            world.GetControl(travelerId).ApplyTransform();
        }
        State = ControlInternalPathPlaybackState.Stopped;
        ElapsedSeconds = 0;
        ProgressChanged?.Invoke();
    }
    private void ReleaseCurrent()
    {
        if (current is not null)
        {
            current.ProgressChanged -= Tick;
            current.Dispose(false);
            current = null;
        }
    }
    private void Release()
    {
        ReleaseCurrent();
        coordinateSpace?.Dispose();
        coordinateSpace = null;
    }
    public void Dispose()
    {
        if (!disposed)
        {
            disposed = true;
            world.Removing -= Stop;
            if (State != ControlInternalPathPlaybackState.Idle)
            {
                Stop();
            }
        }
    }
}
