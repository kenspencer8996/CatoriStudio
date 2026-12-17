using System.Windows;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public sealed class WorldPathPlayback : IDisposable
{
    private readonly ModelWorld models;
    private readonly HashSet<Guid> actionTargets = new();
    private readonly List<WorldPathPlayer> players = new();
    private readonly List<WorldConnectedPathPlayer> connected = new();
    private readonly FrameworkElement? context;
    public Func<IReadOnlyList<WorldPathDefinition>>? PathResolver {
        get;
        set;
    }
    public bool IsUpdatingRouteSelection { get; private set; }
    public Guid ExecutionId {
        get;
        private set;
    }
    public WorldPathPlayer? Current => players.FirstOrDefault() ?? connected.FirstOrDefault()?.Current;
    public IReadOnlyList<WorldPathPlayer> ActivePaths => players.Concat(connected.Select(program => program.Current).OfType<WorldPathPlayer>()).ToArray();
    public event Action<ControlInternalPathLogEntry>? Logged;
    public event Action? Changed;
    public Func<WorldPathDefinition, Action<double>>? KeyframeRunnerFactory {
        get;
        set;
    }
    public WorldPathPlayback(ModelWorld models) : this(models, null)
    {
    }
    public WorldPathPlayback(ModelWorld models, FrameworkElement? context)
    {
        this.context = context;
        this.models = models;
        models.Removing += Stop;
    }
    public void Play(WorldPathDefinition definition)
    {
        if (definition.TargetInstanceId == Guid.Empty)
        {
            throw new InvalidOperationException("Assign a world model to path '" + definition.Name + "' before playback.");
        }
        PlayAll(new[] { definition });
    }
    public void PlayAll(IEnumerable<WorldPathDefinition> definitions)
    {
        PlayCore(definitions, false);
    }
    public void StartPath(Guid pathId, Guid targetId)
    {
        var available = PathResolver?.Invoke() ?? throw new InvalidOperationException("No path collection is configured.");
        var path = available.SingleOrDefault(item => item.PathId == pathId)
            ?? throw new ArgumentException("The keyframe's selected path no longer exists.");
        if (path.TargetInstanceId != targetId || targetId == Guid.Empty)
        {
            throw new ArgumentException("The selected path must be assigned to the keyframe target.");
        }
        if (players.Any(player => player.TargetInstanceId == targetId) || connected.Any(player => player.TravelerId == targetId))
        {
            throw new InvalidOperationException("That model already has an active path. Stop playback before starting another route for it.");
        }
        PlayCore(new[] { path }, true);
    }
    private void PlayCore(IEnumerable<WorldPathDefinition> definitions, bool append)
    {
        bool retainPause = append && ActivePaths.Count > 0 && ActivePaths.All(player => player.IsPaused);
        var requested = definitions.ToArray();
        var available = PathResolver?.Invoke() ?? requested;
        var roots = WorldPlaybackSelection.Roots(requested, available);
        var scope = WorldPlaybackSelection.Scope(roots, available);
        var all = WorldPathSerialization.Read(WorldPathSerialization.Write(scope));
        WorldPathProgram.RefreshConnections(models, all);
        WorldPathProgram.Validate(models, all);
        WorldPathStartProgram.Validate(models, all);
        foreach (var id in all.SelectMany(WorldPathStartAction.References).Distinct())
        {
            var future = all.Single(path => path.PathId == id);
            var validation = new WorldPathPlayer(models.GetControl(future.TargetInstanceId), future, KeyframeRunnerFactory?.Invoke(future));
            validation.Dispose(false);
        }
        var paths = roots.Select(path => all.Single(item => item.PathId == path.PathId)).ToList();
        if (paths.Count == 0)
        {
            throw new InvalidOperationException("Create a 3D path and assign a world model first.");
        }
        if (paths.Select(path => path.TargetInstanceId).Distinct().Count() != paths.Count)
        {
            throw new InvalidOperationException("Play All requires one path per model. Select a single path when a model has several routes.");
        }
        var rotations = new List<Action>();
        var runtime = all.ToList();
        for (int i = 0; i < paths.Count; i++)
        {
            var root = paths[i];
            if (root.NextPathId is null && root.RouteSet is null) continue;
            int alternative = root.RouteSet is { } set ? set.Mode == "Random" ? Random.Shared.Next(set.Routes.Count)
                : set.Mode == "First route" ? 0 : root.RouteSetNextIndex % set.Routes.Count : 0;
            var chain = WorldRouteProgram.Compile(root, all, alternative);
            runtime.RemoveAll(p => p.PathId == root.PathId);
            runtime.AddRange(chain);
            paths[i] = chain[0];
            if (root.RouteSet?.Mode == "Alternate")
            {
                var original = requested.Single(p => p.PathId == root.PathId);
                int next = (alternative + 1) % root.RouteSet.Routes.Count;
                rotations.Add(() => original.RouteSetNextIndex = next);
            }
        }
        all = runtime;
        var prepared = new List<WorldPathPlayer>();
        var preparedConnected = new List<WorldConnectedPathPlayer>();
        foreach (var path in paths)
        {
            if (path.InternalTraversal is not null || path.NextPathId is not null)
            {
                preparedConnected.Add(new WorldConnectedPathPlayer(models, context ?? models.AnimationContext, all, path, KeyframeRunnerFactory));
                continue;
            }
            var target = models.GetControl(path.TargetInstanceId);
            foreach (var frame in path.Keyframes)
            {
                var actionTarget = models.GetControl(frame.TargetInstanceId == Guid.Empty ? path.EffectiveActionTargetInstanceId : frame.TargetInstanceId);
                WorldModelActionCatalog.Validate(actionTarget, new[] { frame });
            }
            prepared.Add(new WorldPathPlayer(target, path, KeyframeRunnerFactory?.Invoke(path)) { TargetWorld = models });
        }
        if (!append)
        {
            Stop();
        }
        var previousActionTargets = actionTargets.ToHashSet();
        foreach (var path in paths.Where(path => path.ActionTargetInstanceId != Guid.Empty))
        {
            actionTargets.Add(path.ActionTargetInstanceId);
        }
        foreach (var frame in paths.SelectMany(path => path.Keyframes).Where(frame => frame.TargetInstanceId != Guid.Empty && !paths.Any(path => path.TargetInstanceId == frame.TargetInstanceId)))
        {
            actionTargets.Add(frame.TargetInstanceId);
        }
        foreach (var id in actionTargets.Except(previousActionTargets))
        {
            models.GetControl(id).Actions.Reset();
        }
        if (!append)
        {
            ExecutionId = Guid.NewGuid();
        }
        connected.AddRange(preparedConnected);
        players.AddRange(prepared);
        foreach (var program in preparedConnected)
        {
            program.Changed += Notify;
            program.Logged += ForwardLog;
            program.Play();
        }
        foreach (var player in prepared)
        {
            player.ProgressChanged += Notify;
            player.Play();
        }
        if (retainPause)
        {
            foreach (var player in prepared)
            {
                player.Pause();
            }
            foreach (var program in preparedConnected)
            {
                program.Pause();
            }
        }
        IsUpdatingRouteSelection = true;
        try { foreach (var rotate in rotations) rotate(); } finally { IsUpdatingRouteSelection = false; }
        Notify();
    }
    private void ForwardLog(ControlInternalPathLogEntry entry)
    {
        Logged?.Invoke(entry);
    }
    public void AdvanceTime(double seconds)
    {
        var activePrograms = connected.ToArray();
        var activePlayers = players.ToArray();
        foreach (var program in activePrograms)
        {
            program.AdvanceTime(seconds);
        }
        foreach (var player in activePlayers)
        {
            player.AdvanceTime(seconds);
        }
        Notify();
    }
    private void Notify()
    {
        Changed?.Invoke();
    }
    public void HoldTraveler(Guid travelerId)
    {
        foreach (var program in connected.Where(program => program.TravelerId == travelerId))
        {
            program.Hold();
        }
    }
    public void ReleaseTraveler(Guid travelerId)
    {
        foreach (var program in connected.Where(program => program.TravelerId == travelerId))
        {
            program.ReleaseHold();
        }
    }
    public void Pause()
    {
        foreach (var program in connected.ToArray())
        {
            program.Pause();
        }
        foreach (var player in players.ToArray())
        {
            player.Pause();
        }
        foreach (var id in actionTargets)
        {
            models.GetControl(id).Actions.Pause();
        }
        Notify();
    }
    public void Resume()
    {
        foreach (var program in connected.ToArray())
        {
            program.Resume();
        }
        foreach (var player in players.ToArray())
        {
            player.Resume();
        }
        foreach (var id in actionTargets)
        {
            models.GetControl(id).Actions.Resume();
        }
        Notify();
    }
    public void Step(double distance)
    {
        foreach (var program in connected.ToArray())
        {
            program.Step(distance);
        }
        foreach (var player in players.ToArray())
        {
            player.Step(distance);
        }
        foreach (var id in actionTargets)
        {
            models.GetControl(id).Actions.Pause();
        }
        Notify();
    }
    public void Stop()
    {
        foreach (var program in connected.ToArray())
        {
            program.Changed -= Notify;
            program.Logged -= ForwardLog;
            program.Dispose();
        }
        connected.Clear();
        ExecutionId = Guid.Empty;
        foreach (var player in players.ToArray())
        {
            player.ProgressChanged -= Notify;
            player.Dispose();
        }
        players.Clear();
        foreach (var id in actionTargets)
        {
            models.GetControl(id).Actions.Reset();
        }
        actionTargets.Clear();
        Notify();
    }
    public void Dispose()
    {
        models.Removing -= Stop;
        Stop();
    }
}


