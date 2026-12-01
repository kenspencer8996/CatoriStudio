using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed class KeyframePropertiesDocument
{
    private readonly string _file;
    private string _original;
    private readonly JsonObject _root;
    public JsonObject Frame { get; }

    public KeyframePropertiesDocument(string file, int index, string expectedPath, double expectedDistance)
    {
        _file = file;
        _original = File.ReadAllText(file);
        _root = JsonNode.Parse(_original)?.AsObject() ?? throw new InvalidDataException("Invalid keyframe file.");
        var frames = _root["Frames"]?.AsArray() ?? throw new InvalidDataException("No Frames list in the keyframe file.");
        Frame = index >= 0 && index < frames.Count && frames[index] is JsonObject frame
            ? frame : throw new InvalidOperationException("The keyframe list changed. Close properties and try again.");
        if (Frame["PathName"]?.GetValue<string>() != expectedPath || Frame["KeyframeDistance"]?.Deserialize<double>() != expectedDistance)
            throw new InvalidOperationException("The keyframe list changed. Close properties and try again.");
    }

    public const double DistanceTolerance = 0.000001;
    public bool IsNewFrame { get; private set; }

    public KeyframePropertiesDocument(string file, string path, double distance, string controlName, string? legacyName = null)
    {
        _file = file;
        _original = File.Exists(file) ? File.ReadAllText(file) : "";
        _root = _original.Length == 0 ? new JsonObject { ["Frames"] = new JsonArray() }
            : JsonNode.Parse(_original)?.AsObject() ?? throw new InvalidDataException("Invalid keyframe file.");
        var frames = _root["Frames"]?.AsArray() ?? throw new InvalidDataException("No Frames list in the keyframe file.");
        var matches = frames.OfType<JsonObject>().Where(frame => string.Equals(frame["PathName"]?.GetValue<string>(), path, StringComparison.OrdinalIgnoreCase)
            && Math.Abs((frame["KeyframeDistance"]?.GetValue<double>() ?? double.NaN) - distance) <= DistanceTolerance).ToArray();
        var forControl = matches.Where(frame => frame["Actions"]?.AsArray().Any(action =>
            (string.Equals(action?["ControlName"]?.GetValue<string>(), controlName, StringComparison.OrdinalIgnoreCase)
                || legacyName is not null && string.Equals(action?["ControlName"]?.GetValue<string>(), legacyName, StringComparison.OrdinalIgnoreCase))) == true).ToArray();
        if (forControl.Length > 1 || forControl.Length == 0 && matches.Length > 1)
        {
            throw new InvalidOperationException("Multiple keyframes match this position. Resolve them in the keyframe editor first.");
        }
        Frame = forControl.FirstOrDefault() ?? matches.FirstOrDefault() ?? new JsonObject
        {
            ["PathName"] = path,
            ["KeyframeDistance"] = distance,
            ["Actions"] = new JsonArray()
        };
        IsNewFrame = Frame.Parent is null;
        if (IsNewFrame)
        {
            frames.Add(Frame);
        }
    }

    public string Save()
    {
        if (string.IsNullOrWhiteSpace(Frame["PathName"]?.GetValue<string>())) throw new InvalidDataException("Choose a path.");
        double distance = Frame["KeyframeDistance"]?.Deserialize<double>() ?? double.NaN;
        if (!double.IsFinite(distance) || distance < 0) throw new InvalidDataException("Distance must be a finite number of zero or greater.");
        foreach (var action in Frame["Actions"]?.AsArray() ?? throw new InvalidDataException("Actions list is required."))
        {
            if (string.IsNullOrWhiteSpace(action?["ControlName"]?.GetValue<string>())) throw new InvalidDataException("Each action needs a control name.");
            string json = action?["ActionJson"]?.GetValue<string>() ?? "";
            if (JsonNode.Parse(json) is not JsonObject) throw new InvalidDataException("Each action payload must be a JSON object.");
        }
        string next = _root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        string temporary = _file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        string backupFolder = Path.Combine(Path.GetDirectoryName(_file)!, "Backups");
        string backup = Path.Combine(backupFolder, Path.GetFileNameWithoutExtension(_file) + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "." + Guid.NewGuid().ToString("N") + ".before-properties.json");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(temporary, next);
            if ((File.Exists(_file) ? File.ReadAllText(_file) : "") != _original)
                throw new InvalidOperationException("The keyframe file changed in another editor. Close and reopen properties to load the latest version.");
            Directory.CreateDirectory(backupFolder);
            if (File.Exists(_file))
            {
                File.Replace(temporary, _file, backup);
            }
            else
            {
                File.Move(temporary, _file);
            }
            _original = next;
            return backup;
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
