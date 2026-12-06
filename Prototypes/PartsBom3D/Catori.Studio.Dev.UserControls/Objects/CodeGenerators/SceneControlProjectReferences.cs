using Catori.Studio.Dev.Data.Entities;
using System.IO;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class SceneControlProjectReferences
{
    public static void Ensure(string targetFolder, IEnumerable<ViewSceneEntity> scenes)
    {
        var sources = scenes.Where(scene => !string.IsNullOrWhiteSpace(scene.UserControlXamlPath))
            .Select(scene => SceneUserControlSource.Read(scene.UserControlXamlPath))
            .Where(source => !source.IsSharpDX)
            .Select(source => source.ProjectPath).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (sources.Count == 0)
        {
            return;
        }
        var projects = Directory.GetFiles(targetFolder, "*.csproj");
        if (projects.Length != 1)
        {
            throw new InvalidOperationException("Choose a target game folder containing exactly one .csproj to host user-control scenes.");
        }
        string target = Path.GetFullPath(projects[0]);
        var document = XDocument.Load(target);
        var root = document.Root ?? throw new InvalidOperationException("The target project is invalid.");
        bool changed = false;
        foreach (string source in sources)
        {
            if (string.Equals(target, source, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            if (root.Descendants().Where(element => element.Name.LocalName == "ProjectReference")
                .Any(element => string.Equals(Path.GetFileName(element.Attribute("Include")?.Value), "CatoriUCLibrary.csproj", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            if (ReferencesProject(source, target, new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"'{source}' already depends on the target game. Use a control in the game itself or an independent library to avoid a circular project reference.");
            }
            if (root.Descendants().Where(element => element.Name.LocalName == "ProjectReference")
                .Any(element => string.Equals(Path.GetFullPath(Path.Combine(targetFolder, element.Attribute("Include")?.Value ?? string.Empty)), source, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            var group = new XElement(root.Name.Namespace + "ItemGroup",
                new XElement(root.Name.Namespace + "ProjectReference",
                    new XAttribute("Include", Path.GetRelativePath(targetFolder, source))));
            root.Add(group);
            changed = true;
        }
        if (changed)
        {
            document.Save(target);
        }
    }

    private static bool ReferencesProject(string project, string target, HashSet<string> visited)
    {
        if (!visited.Add(project))
        {
            return false;
        }
        if (string.Equals(project, target, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        var document = XDocument.Load(project);
        foreach (var reference in document.Descendants().Where(element => element.Name.LocalName == "ProjectReference"))
        {
            string include = reference.Attribute("Include")?.Value ?? string.Empty;
            if (include.Contains('$'))
            {
                continue;
            }
            string path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(project)!, include));
            if (File.Exists(path) && ReferencesProject(path, target, visited))
            {
                return true;
            }
        }
        return false;
    }
}
