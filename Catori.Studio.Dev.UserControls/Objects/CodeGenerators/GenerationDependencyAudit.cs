using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class GenerationDependencyAudit
{
    public static void Run(string projectFolder, GenerationAssetPackager assets)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Visit(Directory.EnumerateFiles(projectFolder, "*.csproj").Single(), assets, visited);
    }

    private static void Visit(string projectPath, GenerationAssetPackager assets, HashSet<string> visited)
    {
        projectPath = Path.GetFullPath(projectPath);
        if (!visited.Add(projectPath))
        {
            return;
        }
        if (!File.Exists(projectPath))
        {
            throw new FileNotFoundException("Deployment project dependency was not found.", projectPath);
        }
        string folder = Path.GetDirectoryName(projectPath)!;
        XDocument project = XDocument.Load(projectPath);
        foreach (XElement item in project.Descendants())
        {
            if (item.Name.LocalName == "ProjectReference")
            {
                string reference = (string?)item.Attribute("Include") ?? string.Empty;
                if (reference.Contains("$(", StringComparison.Ordinal))
                {
                    throw new InvalidDataException("Cannot audit an unevaluated project reference: " + reference);
                }
                Visit(Path.Combine(folder, reference), assets, visited);
            }
            else if (item.Name.LocalName == "HintPath")
            {
                string dll = Path.GetFullPath(Path.Combine(folder, item.Value));
                if (!File.Exists(dll))
                {
                    throw new FileNotFoundException("External DLL dependency was not found.", dll);
                }
                GenerationRunLog.Current?.WriteInfo("DLL dependency (verify CopyLocal/publish): " + dll);
            }
        }
        // Include entire image directories, so dynamically selected animation frames
        // are copied even when no individual frame occurs in a literal reference.
        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(folder, file);
            string[] segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (segments.Any(segment => segment is "bin" or "obj" or ".git"))
            {
                continue;
            }
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".ico" or ".webp" or ".svg" or ".tif" or ".tiff")
            {
                assets.CopyImage(file);
            }
            else if (extension is ".cs" or ".xaml" or ".json" or ".config")
            {
                string text = File.ReadAllText(file);
                foreach (Match image in Regex.Matches(text, @"[A-Za-z]:[\\/][^""\r\n<>]*?\.(?:png|jpe?g|gif|bmp|ico|webp|svg|tiff?)", RegexOptions.IgnoreCase))
                {
                    string source = image.Value;
                    while (source.Contains("\\\\", StringComparison.Ordinal))
                    {
                        source = source.Replace("\\\\", "\\", StringComparison.Ordinal);
                    }
                    if (File.Exists(source))
                    {
                        assets.CopyImage(source);
                    }
                    else
                    {
                        GenerationRunLog.Current?.Warning("Missing image dependency in " + file + ": " + source);
                    }
                }
                foreach (Match match in Regex.Matches(text, @"[A-Za-z]:[\\/][^""\r\n<>]+"))
                {
                    GenerationRunLog.Current?.Warning($"External path in {file}: {match.Value}. Runtime code must resolve it from AppContext.BaseDirectory.");
                }
                if (extension == ".cs" && Regex.IsMatch(text, @"catch\s*(?:\([^)]*\))?\s*\{"))
                {
                    GenerationRunLog.Current?.WriteInfo("Exception handler audit: " + file);
                }
            }
            else if (extension is ".db" or ".sqlite" or ".sqlite3" or ".dll" or ".txt")
            {
                GenerationRunLog.Current?.WriteInfo("Deployment resource (verify project copy metadata): " + file);
            }
        }
    }
}
