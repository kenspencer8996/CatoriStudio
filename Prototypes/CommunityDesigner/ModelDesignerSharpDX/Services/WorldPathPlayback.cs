using ModelDesignerSharpDX.Models;
namespace ModelDesignerSharpDX.Services;
public sealed class WorldPathPlayback : IDisposable
{
    private readonly ModelWorld models;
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
            .Where(path => path.StreetInstanceId is null || path.TargetInstanceId != Guid.Empty || path.Keyframes.Count > 0).ToList();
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
            WorldModelActionCatalog.Validate(target.Definition.ModelPath, path.Keyframes);
            prepared.Add(new WorldPathPlayer(target, path, KeyframeRunnerFactory?.Invoke(path)));
        }
        Stop();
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
        Notify();
    }
    public void Resume()
    {
        foreach (var player in players)
        {
            player.Resume();
        }
        Notify();
    }
    public void Step(double distance)
    {
        foreach (var player in players)
        {
            player.Step(distance);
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
        Notify();
    }
    public void Dispose()
    {
        models.Removing -= Stop;
        Stop();
    }
}
