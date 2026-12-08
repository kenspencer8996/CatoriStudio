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
        PlayAll(new[] { definition });
    }
    public void PlayAll(IEnumerable<WorldPathDefinition> definitions)
    {
        var requested = definitions.ToArray();
        var available = PathResolver?.Invoke() ?? requested;
        var all = WorldPathSerialization.Read(WorldPathSerialization.Write(available.Where(path => !requested.Any(item => item.PathId == path.PathId)).Concat(requested)));
        WorldPathProgram.RefreshConnections(models, all);
        WorldPathProgram.Validate(models, all);
        var continuations = requested.Where(path => path.InternalTraversal is not null).Select(path => path.InternalTraversal!.ResumePathId).ToHashSet();
        if (requested.Length > 1) continuations.UnionWith(WorldRouteProgram.TemplateIds(all));
        var paths = requested.Where(path => !continuations.Contains(path.PathId)).Select(path => all.Single(item => item.PathId == path.PathId))
            .Where(path => path.TargetInstanceId != Guid.Empty || path.StreetInstanceId is null && path.OwnerInstanceId is null).ToList();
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
        Stop();
        foreach (var path in paths.Where(path => path.ActionTargetInstanceId != Guid.Empty))
        {
            actionTargets.Add(path.ActionTargetInstanceId);
        }
        foreach (var frame in paths.SelectMany(path => path.Keyframes).Where(frame => frame.TargetInstanceId != Guid.Empty && !paths.Any(path => path.TargetInstanceId == frame.TargetInstanceId)))
        {
            actionTargets.Add(frame.TargetInstanceId);
        }
        foreach (var id in actionTargets)
        {
            models.GetControl(id).Actions.Reset();
        }
        ExecutionId = Guid.NewGuid();
        connected.AddRange(preparedConnected);
        foreach (var program in connected)
        {
            program.Changed += Notify;
            program.Logged += ForwardLog;
            program.Play();
        }
        players.AddRange(prepared);
        foreach (var player in players)
        {
            player.ProgressChanged += Notify;
            player.Play();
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
        foreach (var program in connected)
        {
            program.AdvanceTime(seconds);
        }
        foreach (var player in players)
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
        foreach (var program in connected)
        {
            program.Pause();
        }
        foreach (var player in players)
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
        foreach (var program in connected)
        {
            program.Resume();
        }
        foreach (var player in players)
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
        foreach (var program in connected)
        {
            program.Step(distance);
        }
        foreach (var player in players)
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
        foreach (var program in connected)
        {
            program.Changed -= Notify;
            program.Logged -= ForwardLog;
            program.Dispose();
        }
        connected.Clear();
        ExecutionId = Guid.Empty;
        foreach (var player in players)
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


