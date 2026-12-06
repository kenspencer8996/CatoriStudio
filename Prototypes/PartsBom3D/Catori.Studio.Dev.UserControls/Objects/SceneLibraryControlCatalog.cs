using System.IO;
using System.Xml.Linq;
using Catori.Studio.Dev.Data.Entities;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class SceneLibraryControlCatalog
{
    public const string ModelBackgroundPath = @"C:\Development\Gaming\ModelTesterSharpDX\RoomDesignerSharpDX\Views\ModelSceneBackgroundSharpDXUC.xaml";

    public static string BuildingBuilderPath => Path.Combine(Path.GetDirectoryName(ModelBackgroundPath)!, "BuildingSceneSharpDXUC.xaml");

    public static IReadOnlyList<SceneLibraryControlChoice> GetControls(string currentPath, ViewWorldType? worldType = null)
    {
        string folder = @"C:\Development\Gaming\Catori2026\Catori_2026_v1\CatoriUCLibrary";
        if (!Directory.Exists(folder))
        {
            folder = @"C:\Development\Gaming\CatoriApp2027\CatoriUCLibrary";
        }
        if (!string.IsNullOrWhiteSpace(currentPath) && File.Exists(currentPath))
        {
            try
            {
                var current = SceneUserControlSource.Read(currentPath);
                if (current.AssemblyName == "CatoriUCLibrary")
                {
                    folder = Path.GetDirectoryName(current.ProjectPath)!;
                }
            }
            catch (InvalidOperationException)
            {
                // Existing external scenes must be reassigned to a library control.
            }
        }
        var controls = new List<SceneLibraryControlChoice>();
        foreach (string path in Directory.EnumerateFiles(folder, "*.xaml", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(folder, path);
            if (relative.Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin"))
            {
                continue;
            }
            try
            {
                var source = SceneUserControlSource.Read(path);
                bool threeDimensional = source.IsSharpDX || XDocument.Load(path).Descendants()
                    .Any(element => element.Name.LocalName is "Viewport3D" or "Viewport3DX" or "HelixViewport3D");
                if (worldType is null || threeDimensional == (worldType == ViewWorldType.ThreeDimensional))
                {
                    controls.Add(new SceneLibraryControlChoice(source.Namespace + "." + source.ClassName, path));
                }
            }
            catch (InvalidOperationException)
            {
                // Skip windows and resource dictionaries.
            }
        }
        if (worldType != ViewWorldType.TwoDimensional && File.Exists(ModelBackgroundPath))
        {
            controls.Add(new SceneLibraryControlChoice("3D model background (SharpDX)", ModelBackgroundPath));
        }
        if (worldType != ViewWorldType.TwoDimensional && File.Exists(BuildingBuilderPath))
        {
            controls.Add(new SceneLibraryControlChoice("3D Building Builder (SharpDX)", BuildingBuilderPath));
        }
        string roomPath = Path.Combine(Path.GetDirectoryName(ModelBackgroundPath)!, "StudioRoomSharpDXUC.xaml");
        if (worldType != ViewWorldType.TwoDimensional && File.Exists(roomPath) && !controls.Any(control => control.XamlPath == roomPath))
        {
            controls.Add(new SceneLibraryControlChoice("3D RoomBuilder (SharpDX)", roomPath));
        }
        return controls.OrderBy(control => control.DisplayName).ToList();
    }
}
