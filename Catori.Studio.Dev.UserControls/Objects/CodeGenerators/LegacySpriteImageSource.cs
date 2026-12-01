using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class LegacySpriteImageSource
{
    public static string Resolve(string source)
    {
        if (File.Exists(source) || !Path.IsPathRooted(source))
        {
            return source;
        }
        var split = Directory.GetParent(source);
        if (split?.Name.Contains("_split_", StringComparison.OrdinalIgnoreCase) != true
            || !string.Equals(split.Parent?.Name, "StoreSplits", StringComparison.OrdinalIgnoreCase)
            || split.Parent.Parent == null)
        {
            return source;
        }
        string relocated = Path.Combine(split.Parent.Parent.FullName, "Products", Path.GetFileName(source));
        if (!File.Exists(relocated))
        {
            return source;
        }
        GenerationRunLog.Current?.Warning($"Legacy sprite image '{source}' now resolves to '{relocated}'. Update its Studio definition to the new image location.");
        return relocated;
    }
}
