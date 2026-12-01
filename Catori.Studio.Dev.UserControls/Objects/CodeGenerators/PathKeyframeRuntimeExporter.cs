using System.IO;
using System.Xml.Linq;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class PathKeyframeRuntimeExporter
{
    public static void Ensure(string gameFolder, bool needsAirliner)
    {
        string assets = Path.Combine(AppContext.BaseDirectory, "KeyframeRuntime");
        var projects = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Visit(string project)
        {
            project = Path.GetFullPath(project);
            if (!File.Exists(project) || !visited.Add(project))
            {
                return;
            }
            projects[Path.GetFileNameWithoutExtension(project)] = project;
            var xml = XDocument.Load(project);
            foreach (var reference in xml.Descendants().Where(element => element.Name.LocalName == "ProjectReference"))
            {
                string? relative = (string?)reference.Attribute("Include");
                if (!string.IsNullOrWhiteSpace(relative))
                {
                    Visit(Path.Combine(Path.GetDirectoryName(project)!, relative));
                }
            }
        }
        foreach (string project in Directory.EnumerateFiles(gameFolder, "*.csproj"))
        {
            Visit(project);
        }
        var libraries = needsAirliner ? new[] { "CatoriInterfaces", "CatoriShared", "CatoriUCLibrary" } : new[] { "CatoriInterfaces", "CatoriShared" };
        foreach (string library in libraries)
        {
            if (!projects.TryGetValue(library, out string? project))
            {
                throw new InvalidOperationException($"Keyframes require a source project reference to {library}.");
            }
            string folder = Path.Combine(assets, library);
            if (!Directory.Exists(folder))
            {
                throw new DirectoryNotFoundException("Packaged keyframe runtime source is missing: " + folder);
            }
            foreach (string source in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            {
                string destination = Path.Combine(Path.GetDirectoryName(project)!, Path.GetRelativePath(folder, source));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                if (!File.Exists(destination) || !File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(destination)))
                {
                    File.Copy(source, destination, true);
                }
            }
            if (library == "CatoriUCLibrary")
            {
                var xml = XDocument.Load(project);
                // Older generated projects can still contain the retired screen-heading implementation.
                // Exclude that known file without deleting user project source.
                XNamespace projectNamespace = xml.Root!.Name.Namespace;
                const string retiredAttitude = "Views/Airliner3D/Airplane3DUC.ScreenAttitude.cs";
                if (!xml.Descendants().Any(element => element.Name.LocalName == "Compile"
                    && ((string?)element.Attribute("Remove"))?.Replace('\\', '/') == retiredAttitude))
                {
                    xml.Root.Add(new XElement(projectNamespace + "ItemGroup",
                        new XElement(projectNamespace + "Compile", new XAttribute("Remove", retiredAttitude))));
                    xml.Save(project);
                }
                if (!xml.Descendants().Any(element => element.Name.LocalName == "PackageReference" && (string?)element.Attribute("Include") == "HelixToolkit.Wpf"))
                {
                    XNamespace ns = xml.Root!.Name.Namespace;
                    xml.Root.Add(new XElement(ns + "ItemGroup", new XElement(ns + "PackageReference", new XAttribute("Include", "HelixToolkit.Wpf"), new XAttribute("Version", "3.1.2"))));
                    xml.Save(project);
                }
            }
        }
    }
}
