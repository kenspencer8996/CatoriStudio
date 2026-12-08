using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects;

public sealed record SceneUserControlSource(string Namespace, string ClassName, string AssemblyName, string ProjectPath)
{
    public bool IsRoom => Namespace == "CatoriUCLibrary.Views" && ClassName == "Room3DSceneUC";
    public bool IsModelBackground => Namespace == "RoomDesignerSharpDX.Views" && ClassName is "ModelSceneBackgroundSharpDXUC" or "BuildingSceneSharpDXUC";
    public bool IsBuildingScene => Namespace == "RoomDesignerSharpDX.Views" && ClassName == "BuildingSceneSharpDXUC";
    public bool IsSharpDX => IsRoom || IsModelBackground || Namespace == "RoomDesignerSharpDX.Views" && ClassName == "StudioRoomSharpDXUC";

    public static string ResolvePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || File.Exists(path))
        {
            return path;
        }
        string file = Path.GetFileName(path);
        string? relative = file switch
        {
            "StudioRoomSharpDXUC.xaml" or "ModelSceneBackgroundSharpDXUC.xaml" or "BuildingSceneSharpDXUC.xaml" => Path.Combine("RoomDesignerSharpDX", "Views", file),
            "Room3DSceneUC.xaml" => Path.Combine("CatoriUCLibrary", "Views", "Room3D", file),
            _ => null
        };
        if (relative is null)
        {
            return path;
        }
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            foreach (string candidate in new[] { Path.Combine(directory.FullName, relative), Path.Combine(directory.FullName, "ModelRuntime", relative) })
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
        }
        return path;
    }
    private static SceneUserControlSource? ReadPackagedBuiltin(string path, string type)
    {
        string? relative = type switch
        {
            "CatoriUCLibrary.Views.Room3DSceneUC" => Path.Combine("CatoriUCLibrary", "Views", "Room3D", "Room3DSceneUC.xaml"),
            "RoomDesignerSharpDX.Views.StudioRoomSharpDXUC" => Path.Combine("RoomDesignerSharpDX", "Views", "StudioRoomSharpDXUC.xaml"),
            "RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC" => Path.Combine("RoomDesignerSharpDX", "Views", "ModelSceneBackgroundSharpDXUC.xaml"),
            "RoomDesignerSharpDX.Views.BuildingSceneSharpDXUC" => Path.Combine("RoomDesignerSharpDX", "Views", "BuildingSceneSharpDXUC.xaml"),
            _ => null
        };
        if (relative is null) return null;
        string full = Path.GetFullPath(path);
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string expected = Path.Combine(directory.FullName, "ModelRuntime", relative);
            if (!string.Equals(full, expected, StringComparison.OrdinalIgnoreCase)) continue;
            int separator = type.LastIndexOf('.');
            string assembly = type.StartsWith("CatoriUCLibrary.", StringComparison.Ordinal) ? "CatoriUCLibrary" : "RoomDesignerSharpDX";
            return new SceneUserControlSource(type[..separator], type[(separator + 1)..], assembly, string.Empty);
        }
        return null;
    }
    public static SceneUserControlSource Read(string path)
    {
        path = ResolvePath(path);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException("Select an existing UserControl .xaml file.");
        }
        var document = XDocument.Load(path);
        if (document.Root?.Name != XName.Get("UserControl", "http://schemas.microsoft.com/winfx/2006/xaml/presentation"))
        {
            throw new InvalidOperationException("Choose a UserControl, rather than a Window or resource dictionary.");
        }
        string type = document.Root.Attribute(XName.Get("Class", "http://schemas.microsoft.com/winfx/2006/xaml"))?.Value ?? string.Empty;
        if (!Regex.IsMatch(type, @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)+$"))
        {
            throw new InvalidOperationException("The UserControl must have a valid fully qualified x:Class.");
        }
        // Built-in SharpDX scenes are compiled into Studio. Their packaged XAML
        // identifies the control; a source project is not needed at runtime.
        var packaged = ReadPackagedBuiltin(path, type);
        if (packaged is not null) return packaged;
        var directory = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(path))!);
        while (directory != null)
        {
            var projects = directory.GetFiles("*.csproj");
            if (projects.Length == 1)
            {
                var project = XDocument.Load(projects[0].FullName);
                string assembly = project.Descendants().FirstOrDefault(element => element.Name.LocalName == "AssemblyName")?.Value
                    ?? Path.GetFileNameWithoutExtension(projects[0].Name);
                if (string.IsNullOrWhiteSpace(assembly) || assembly.Contains('$'))
                {
                    throw new InvalidOperationException("The control project needs a literal AssemblyName.");
                }
                bool modelBackground = assembly == "RoomDesignerSharpDX"
                    && projects[0].Name == "RoomDesignerSharpDX.csproj"
                    && (type == "RoomDesignerSharpDX.Views.ModelSceneBackgroundSharpDXUC" || type == "RoomDesignerSharpDX.Views.StudioRoomSharpDXUC" || type == "RoomDesignerSharpDX.Views.BuildingSceneSharpDXUC");
                if (!modelBackground && (!string.Equals(assembly, "CatoriUCLibrary", StringComparison.Ordinal)
                    || !string.Equals(projects[0].Name, "CatoriUCLibrary.csproj", StringComparison.OrdinalIgnoreCase)
                    || !type.StartsWith("CatoriUCLibrary.", StringComparison.Ordinal)))
                {
                    throw new InvalidOperationException("Choose a CatoriUCLibrary scene control or a SharpDX RoomBuilder/model background control.");
                }
                int separator = type.LastIndexOf('.');
                return new SceneUserControlSource(type[..separator], type[(separator + 1)..], assembly, projects[0].FullName);
            }
            if (projects.Length > 1)
            {
                throw new InvalidOperationException("The control folder contains multiple projects; use a control in an unambiguous project folder.");
            }
            directory = directory.Parent;
        }
        throw new InvalidOperationException("The selected control must belong to a C# WPF project.");
    }
}
