using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using ModelDesignerSharpDX.Models;

namespace ModelDesignerSharpDX.Services;

public sealed class ModelActionMap
{
    public ObservableCollection<ModelMapEntity> Mappings { get; } = new();

    public static string SidecarPath(string modelPath)
    {
        return Path.ChangeExtension(modelPath, ".actions.json");
    }

    public void Load(string path, IEnumerable<string> animationNames)
    {
        var data = JsonSerializer.Deserialize(File.ReadAllText(path), ModelJsonContext.Default.ListModelMapEntity)
            ?? throw new InvalidDataException("The actions JSON must contain an array.");
        Validate(data, animationNames);
        Mappings.Clear();
        foreach (var entry in data)
        {
            Mappings.Add(entry);
        }
    }

    public void Save(string path, IEnumerable<string> animationNames)
    {
        var data = Mappings.ToList();
        Validate(data, animationNames);
        File.WriteAllText(path, JsonSerializer.Serialize(data, ModelJsonContext.Default.ListModelMapEntity));
    }

    public string Resolve(string action, IEnumerable<string> animationNames)
    {
        Validate(Mappings, animationNames);
        return Mappings.SingleOrDefault(entry => string.Equals(entry.ActionName, action, StringComparison.OrdinalIgnoreCase))?.AnimationName
            ?? throw new InvalidOperationException($"Action '{action}' is not mapped for this model.");
    }

    private static void Validate(IEnumerable<ModelMapEntity> entries, IEnumerable<string> animationNames)
    {
        var names = animationNames.ToHashSet(StringComparer.Ordinal);
        var actions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.ActionName) || string.IsNullOrWhiteSpace(entry.AnimationName))
            {
                throw new InvalidDataException("Each action needs ActionName and AnimationName.");
            }
            if (!actions.Add(entry.ActionName))
            {
                throw new InvalidDataException("Duplicate model action: " + entry.ActionName);
            }
            if (!names.Contains(entry.AnimationName))
            {
                throw new InvalidDataException("The model does not contain animation: " + entry.AnimationName);
            }
        }
    }
}
