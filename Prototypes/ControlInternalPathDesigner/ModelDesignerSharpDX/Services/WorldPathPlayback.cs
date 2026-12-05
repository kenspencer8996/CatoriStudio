using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public sealed class WorldPathPlayback : IDisposable
{
    private readonly ModelWorld models;
    private readonly HashSet<Guid> actionTargets = new();
    private readonly List<WorldPathPlayer> players = new();
    public WorldPathPlayer? Current => players.FirstOrDefault();
    public event Action? Changed;
    public Func<WorldPathDefinition, Action<double>>? KeyframeRunnerFactory { get; set; }
    public WorldPathPlayback(ModelWorld models)
    {
        this.models = models;
        models.Removing += Stop;
    }
    public void Play(WorldPathDefinition definition)
    {
        PlayAll(new[] { definition });
    }
    public void PlayAll(IEnumerable<WorldPathDefinition> definitions)
    {
        var paths = WorldPathSerialization.Read(WorldPathSerialization.Write(definitions))
            .Where(path => path.TargetInstanceId != Guid.Empty || path.StreetInstanceId is null && path.OwnerInstanceId is null).ToList();
        if (paths.Count == 0)
        {
            throw new InvalidOperationException("Create a 3D path and assign a world model first.");
        }
        if (paths.Select(path => path.TargetInstanceId).Distinct().Count() != paths.Count)
        {
            throw new InvalidOperationException("Play All requires one path per model. Select a single path when a model has several routes.");
        }
        var prepared = new List<WorldPathPlayer>();
        foreach (var path in paths)
        {
            var target = models.GetControl(path.TargetInstanceId);
            foreach (var frame in path.Keyframes)
            {
                var actionTarget = frame.TargetInstanceId == Guid.Empty ? target : models.GetControl(frame.TargetInstanceId);
                WorldModelActionCatalog.Validate(actionTarget, new[] { frame });
            }
            prepared.Add(new WorldPathPlayer(target, path, KeyframeRunnerFactory?.Invoke(path)));
        }
        Stop();
        foreach (var frame in paths.SelectMany(path => path.Keyframes).Where(frame => frame.TargetInstanceId != Guid.Empty && !paths.Any(path => path.TargetInstanceId == frame.TargetInstanceId)))
        {
            actionTargets.Add(frame.TargetInstanceId);
        }
        foreach (var id in actionTargets)
        {
            models.GetControl(id).Actions.Reset();
        }
        players.AddRange(prepared);
        foreach (var player in players)
        {
            player.ProgressChanged += Notify;
            player.Play();
        }
        Notify();
    }
    private void Notify()
    {
        Changed?.Invoke();
    }
    public void Pause()
    {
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
