using System.Text.Json;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class PathKeyframeCodeGenerator
{
    public static string Apply(string registration, string sceneName, string pathName, string variable, string? viewName = null)
    {
        const string marker = "AutoStart = false,";
        if (!registration.Contains(marker, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Path registration requires AutoStart = false.");
        }
        string setup = "var " + variable + " = CreateSceneKeyframeProcessor("
            + JsonSerializer.Serialize(sceneName) + ", " + JsonSerializer.Serialize(pathName)
            + ", {{PathJson}}, _view.{{CanvasName}}" + (viewName is null ? "" : ", " + JsonSerializer.Serialize(viewName)) + ");\n";
        string options = "ProgressChanged = " + variable + ".ProcessKeyframes,\n"
            + "PathSelected = data => " + variable + ".SetPathLength(CatoriShared.Keyframes.SceneKeyframeStore.PathLength(data)),\n";
        return setup + registration.Replace(marker, options + marker, StringComparison.Ordinal)
            .Replace("RotateWithPath = {{RotateWithPath}}", "RotateWithPath = !" + variable + ".HasFrames && {{RotateWithPath}}", StringComparison.Ordinal);
    }
    public static string ControllerMembers => """
    private readonly Dictionary<Canvas, CatoriShared.Keyframes.SceneKeyframeWatcher> _keyframeWatchers = new();
    private readonly Dictionary<Canvas, Dictionary<string, Action<string>>> _keyframeHandlers = new();
    private void RegisterKeyframeControl(Canvas scene, string name, FrameworkElement control)
    {
        if (!_keyframeHandlers.TryGetValue(scene, out var handlers))
        {
            handlers = new Dictionary<string, Action<string>>(StringComparer.OrdinalIgnoreCase);
            _keyframeHandlers.Add(scene, handlers);
        }
        if (control is CatoriInterfaces.IKeyframeAnimatable animatable)
        {
            handlers[name] = animatable.ExecuteKeyframe;
        }
    }
    private CatoriShared.Keyframes.KeyframeProcessor CreateSceneKeyframeProcessor(string sceneName, string pathName, string pathData, Canvas scene, string? viewName = null)
    {
        if (!_keyframeWatchers.TryGetValue(scene, out var watcher))
        {
            watcher = new CatoriShared.Keyframes.SceneKeyframeWatcher((viewName is null ? CatoriShared.Keyframes.SceneKeyframeStore.FileName(sceneName) : CatoriShared.Keyframes.SceneKeyframeStore.FileName(viewName, sceneName)), scene.Dispatcher);
            _keyframeWatchers.Add(scene, watcher);
        }
        var frames = new CatoriShared.Keyframes.Keyframes
        {
            Frames = watcher.Current.Frames.Where(frame => string.Equals(frame.PathName, pathName, StringComparison.OrdinalIgnoreCase)).ToList()
        };
        var processor = new CatoriShared.Keyframes.KeyframeProcessor(frames,
            CatoriShared.Keyframes.SceneKeyframeStore.PathLength(LayoutItemPathSetSerializer.GetFirstPath(pathData)));
        watcher.DefinitionsChanged += definitions =>
        {
            frames.Frames = definitions.Frames.Where(frame => string.Equals(frame.PathName, pathName, StringComparison.OrdinalIgnoreCase)).ToList();
            processor.Reset();
        };
        processor.KeyframeActionTriggered += action =>
        {
            if (_keyframeHandlers.TryGetValue(scene, out var handlers)
                && handlers.TryGetValue(action.ControlName, out var handler))
            {
                handler(action.ActionJson);
            }
        };
        return processor;
    }
    private static bool HasCarStart(string json)
    {
        using var document = System.Text.Json.JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("Actions", out var actions)
            && actions.ValueKind == System.Text.Json.JsonValueKind.Array
            && actions.EnumerateArray().Any(action => action.TryGetProperty("Action", out var command)
                && command.ValueKind == System.Text.Json.JsonValueKind.String && command.GetString() == "Start");
    }
    private static bool CarHasAuthoredStart(string viewName, string sceneName, string key, string name)
    {
        return CatoriShared.Keyframes.SceneKeyframeStore.Load(viewName, sceneName).Frames.SelectMany(frame => frame.Actions)
            .Any(action => (action.ControlName == key || action.ControlName == name) && HasCarStart(action.ActionJson));
    }
    private void RegisterCarKeyframePath(Canvas scene, string key, string name, string path, string viewName, string sceneName)
    {
        if (!_keyframeHandlers.TryGetValue(scene, out var handlers))
        {
            handlers = new Dictionary<string, Action<string>>(StringComparer.OrdinalIgnoreCase);
            _keyframeHandlers.Add(scene, handlers);
        }
        Action<string> start = json =>
        {
            if (HasCarStart(json) && _sessions.TryGetValue(scene, out var session))
            {
                session.StartPath(path);
            }
        };
        handlers[key] = start;
        handlers[name] = start;
        if (_sessions.TryGetValue(scene, out var current)
            && CarHasAuthoredStart(viewName, sceneName, key, name))
        {
            current.AddDeferredPath(path);
        }
    }
    private void DisposeKeyframeWatchers()
    {
        foreach (var watcher in _keyframeWatchers.Values)
        {
            watcher.Dispose();
        }
        _keyframeWatchers.Clear();
    }
    """;
}
