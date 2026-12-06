using System.IO;
using System.Xml.Linq;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class ModelSceneRuntimeExporter
{
    public static void Ensure(string gameFolder, IEnumerable<ViewSceneEntity> scenes, bool includeWorld = false)
    {
        if (!includeWorld && !scenes.Any(IsRoom))
        {
            return;
        }
        if (includeWorld && !scenes.Any(IsRoom))
        {
            EnsureWorldOnly(gameFolder);
            return;
        }
        string project = Directory.GetFiles(gameFolder, "*.csproj").Single();
        string library = FindLibrary(project, new HashSet<string>(StringComparer.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("SharpDX rooms require a source project reference to CatoriUCLibrary.");
        string packaged = Path.Combine(AppContext.BaseDirectory, "ModelRuntime");
        string runtime = Path.Combine(gameFolder, "SharpDXRuntime");
        CopySources(Path.Combine(packaged, "ModelDesignerSharpDX"), Path.Combine(runtime, "ModelDesignerSharpDX"));
        CopySources(Path.Combine(packaged, "RoomDesignerSharpDX"), Path.Combine(runtime, "RoomDesignerSharpDX"));
        CopySources(Path.Combine(packaged, "CatoriUCLibrary"), Path.GetDirectoryName(library)!);
        RebindInterfaces(project, Path.Combine(runtime, "ModelDesignerSharpDX", "ModelDesignerSharpDX.csproj"));
        string roomProject = Path.Combine(runtime, "RoomDesignerSharpDX", "RoomDesignerSharpDX.csproj");
        var roomXml = XDocument.Load(roomProject);
        foreach (var reference in roomXml.Descendants().Where(item => item.Name.LocalName == "ProjectReference"))
        {
            if (Path.GetFileName((string?)reference.Attribute("Include")) == "CatoriUCLibrary.csproj")
            {
                reference.SetAttributeValue("Include", Path.GetRelativePath(Path.GetDirectoryName(roomProject)!, library));
            }
        }
        roomXml.Save(roomProject);
        var libraryXml = XDocument.Load(library);
        XNamespace libNs = libraryXml.Root!.Name.Namespace;
        if (!libraryXml.Descendants().Any(item => item.Name.LocalName == "PackageReference" && (string?)item.Attribute("Include") == "HelixToolkit.Wpf"))
        {
            libraryXml.Root.Add(new XElement(libNs + "ItemGroup", new XElement(libNs + "PackageReference", new XAttribute("Include", "HelixToolkit.Wpf"), new XAttribute("Version", "3.1.2"))));
            libraryXml.Save(library);
        }
        var xml = XDocument.Load(project);
        XNamespace ns = xml.Root!.Name.Namespace;
        const string include = "SharpDXRuntime/RoomDesignerSharpDX/RoomDesignerSharpDX.csproj";
        if (!xml.Descendants().Any(item => item.Name.LocalName == "ProjectReference" && ((string?)item.Attribute("Include"))?.Replace('\\', '/') == include))
        {
            xml.Root.Add(new XElement(ns + "ItemGroup", new XElement(ns + "ProjectReference", new XAttribute("Include", include))));
        }
        if (!xml.Descendants().Any(item => item.Name.LocalName == "Compile" && (string?)item.Attribute("Remove") == "SharpDXRuntime/**/*.cs"))
        {
            xml.Root.Add(new XElement(ns + "ItemGroup",
                new XElement(ns + "Compile", new XAttribute("Remove", "SharpDXRuntime/**/*.cs")),
                new XElement(ns + "Page", new XAttribute("Remove", "SharpDXRuntime/**/*.xaml"))));
        }
        xml.Save(project);
    }

    public static bool IsRoom(ViewSceneEntity scene)
    {
        if (string.IsNullOrWhiteSpace(scene.UserControlXamlPath))
        {
            return false;
        }
        var source = SceneUserControlSource.Read(scene.UserControlXamlPath);
        return source.IsSharpDX;
    }

    private static void EnsureWorldOnly(string gameFolder)
    {
        string project = Directory.GetFiles(gameFolder, "*.csproj").Single();
        string runtime = Path.Combine(gameFolder, "SharpDXRuntime", "ModelDesignerSharpDX");
        CopySources(Path.Combine(AppContext.BaseDirectory, "ModelRuntime", "ModelDesignerSharpDX"), runtime);
        RebindInterfaces(project, Path.Combine(runtime, "ModelDesignerSharpDX.csproj"));
        var xml = XDocument.Load(project);
        XNamespace ns = xml.Root!.Name.Namespace;
        const string include = "SharpDXRuntime/ModelDesignerSharpDX/ModelDesignerSharpDX.csproj";
        if (!xml.Descendants().Any(item => item.Name.LocalName == "ProjectReference" && ((string?)item.Attribute("Include"))?.Replace('\\', '/') == include))
        {
            xml.Root.Add(new XElement(ns + "ItemGroup", new XElement(ns + "ProjectReference", new XAttribute("Include", include))));
        }
        if (!xml.Descendants().Any(item => item.Name.LocalName == "Compile" && (string?)item.Attribute("Remove") == "SharpDXRuntime/**/*.cs"))
        {
            xml.Root.Add(new XElement(ns + "ItemGroup",
                new XElement(ns + "Compile", new XAttribute("Remove", "SharpDXRuntime/**/*.cs")),
                new XElement(ns + "Page", new XAttribute("Remove", "SharpDXRuntime/**/*.xaml"))));
        }
        xml.Save(project);
    }

    private static string? FindLibrary(string project, HashSet<string> visited, string projectName = "CatoriUCLibrary.csproj")
    {
        project = Path.GetFullPath(project);
        if (!visited.Add(project))
        {
            return null;
        }
        if (Path.GetFileName(project).Equals(projectName, StringComparison.OrdinalIgnoreCase))
        {
            return project;
        }
        foreach (var reference in XDocument.Load(project).Descendants().Where(item => item.Name.LocalName == "ProjectReference"))
        {
            string include = (string?)reference.Attribute("Include") ?? "";
            if (include.Contains('$'))
            {
                continue;
            }
            string target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(project)!, include));
            string? found = File.Exists(target) ? FindLibrary(target, visited, projectName) : null;
            if (found is not null)
            {
                return found;
            }
        }
        return null;
    }

    private static void RebindInterfaces(string project, string modelProject)
    {
        var xml = XDocument.Load(modelProject);
        foreach (string dependency in new[] { "CatoriInterfaces.csproj", "CatoriShared.csproj" })
        {
            string existing = FindLibrary(project, new HashSet<string>(StringComparer.OrdinalIgnoreCase), dependency)
                ?? throw new InvalidOperationException("3D controls require the existing " + dependency + " project.");
            if (dependency == "CatoriInterfaces.csproj")
            {
                CopySources(Path.Combine(AppContext.BaseDirectory, "ModelRuntime", "CatoriInterfaces", "Parts"), Path.Combine(Path.GetDirectoryName(existing)!, "Parts"));
            }
            foreach (var reference in xml.Descendants().Where(element => element.Name.LocalName == "ProjectReference"
                && Path.GetFileName((string?)element.Attribute("Include")) == dependency))
            {
                reference.SetAttributeValue("Include", Path.GetRelativePath(Path.GetDirectoryName(modelProject)!, existing));
            }
        }
        xml.Save(modelProject);
    }
    private static void CopySources(string source, string destination)
    {
        if (!Directory.Exists(source))
        {
            throw new DirectoryNotFoundException("Packaged model runtime is missing: " + source);
        }
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            if (!File.Exists(target) || !File.ReadAllBytes(file).SequenceEqual(File.ReadAllBytes(target)))
            {
                File.Copy(file, target, true);
            }
        }
    }
}
