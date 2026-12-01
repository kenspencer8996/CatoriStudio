using System.IO;
using System.Text.Json;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Services;

public static class StudioPublishResources
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".ico", ".webp", ".svg", ".json"
    };

    public static void Prepare(string projectFile, string publishedFolder)
    {
        string appFolder = Path.GetDirectoryName(Path.GetFullPath(projectFile))!;
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CopyProjectResources(projectFile, publishedFolder, visited);
        // The application owns any resource names shared with its libraries.
        CopyResourceFolders(appFolder, publishedFolder);
        string manifest = Path.Combine(publishedFolder, "Images", "deployment-assets.json");
        if (!File.Exists(manifest))
        {
            throw new FileNotFoundException("Generate game code before publishing: its deployment asset manifest is missing.", manifest);
        }
        string[] resources = JsonSerializer.Deserialize<string[]>(File.ReadAllText(manifest))
            ?? throw new InvalidDataException("The deployment asset manifest is empty.");
        foreach (string resource in resources)
        {
            string file = ContainedPath(publishedFolder, resource);
            if (!File.Exists(file))
            {
                throw new FileNotFoundException("Required publish resource is missing: " + resource, file);
            }
        }
    }

    private static void CopyProjectResources(string projectFile, string output, HashSet<string> visited)
    {
        projectFile = Path.GetFullPath(projectFile);
        if (!visited.Add(projectFile))
        {
            return;
        }
        string folder = Path.GetDirectoryName(projectFile)!;
        XDocument project = XDocument.Load(projectFile);
        foreach (XElement reference in project.Descendants().Where(item => item.Name.LocalName == "ProjectReference"))
        {
            string path = (string?)reference.Attribute("Include") ?? throw new InvalidDataException("A project reference has no path.");
            if (path.Contains("$(", StringComparison.Ordinal))
            {
                throw new InvalidDataException("Cannot resolve publish resource project reference: " + path);
            }
            CopyProjectResources(Path.Combine(folder, path), output, visited);
        }
        CopyResourceFolders(folder, output);
    }

    private static void CopyResourceFolders(string projectFolder, string output)
    {
        foreach (string folderName in new[] { "Images", "Resources", "Assets" })
        {
            string sourceFolder = Path.Combine(projectFolder, folderName);
            if (!Directory.Exists(sourceFolder))
            {
                continue;
            }
            foreach (string file in Directory.EnumerateFiles(sourceFolder, "*", SearchOption.AllDirectories))
            {
                if (folderName == "Images" && !ImageExtensions.Contains(Path.GetExtension(file)))
                {
                    continue;
                }
                string relative = Path.Combine(folderName, Path.GetRelativePath(sourceFolder, file));
                string target = ContainedPath(output, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, true);
            }
        }
    }

    internal static string ContainedPath(string folder, string relative)
    {
        string root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string path = Path.GetFullPath(Path.Combine(root, relative));
        if (Path.IsPathRooted(relative) || !path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Publish resource escapes its deployment folder: " + relative);
        }
        return path;
    }
}
