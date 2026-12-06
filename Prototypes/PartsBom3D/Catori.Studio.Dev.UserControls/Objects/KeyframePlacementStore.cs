using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class KeyframePlacementStore
{
    public static int Add(string file, string path, double distance)
    {
        if (string.IsNullOrWhiteSpace(path) || !double.IsFinite(distance) || distance < 0)
        {
            throw new ArgumentException("Choose a path and a finite distance of zero or greater.");
        }
        string? original = File.Exists(file) ? File.ReadAllText(file) : null;
        var root = original is null ? new JsonObject { ["Frames"] = new JsonArray() }
            : JsonNode.Parse(original)?.AsObject() ?? throw new InvalidDataException("Invalid keyframe file.");
        var frames = root["Frames"]?.AsArray() ?? throw new InvalidDataException("No Frames list in the keyframe file.");
        int index = frames.Count;
        frames.Add(new JsonObject
        {
            ["PathName"] = path,
            ["KeyframeDistance"] = distance,
            ["Actions"] = new JsonArray()
        });
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        string temporary = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            if (original is null)
            {
                File.Move(temporary, file);
            }
            else
            {
                if (File.ReadAllText(file) != original)
                {
                    throw new InvalidOperationException("The keyframe file changed in another editor. Try adding the keyframe again.");
                }
                string backups = Path.Combine(Path.GetDirectoryName(file)!, "Backups");
                Directory.CreateDirectory(backups);
                string backup = Path.Combine(backups, Path.GetFileName(file) + "." + Guid.NewGuid().ToString("N") + ".before-add.json");
                File.Replace(temporary, file, backup);
            }
            return index;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }
}
