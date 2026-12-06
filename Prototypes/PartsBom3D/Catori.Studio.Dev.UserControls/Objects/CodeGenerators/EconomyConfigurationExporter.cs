using System.IO;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class EconomyConfigurationExporter
{
    public static void Export(string startupFolder)
    {
        MasterGameConfigurationStore.Load();
        File.Copy(MasterGameConfigurationStore.FilePath, Path.Combine(startupFolder, "master.game.json"), true);
        string projectPath = Directory.EnumerateFiles(startupFolder, "*.csproj").Single();
        var project = XDocument.Load(projectPath);
        XNamespace ns = project.Root!.Name.Namespace;
        if (!project.Descendants(ns + "None").Any(element => (string?)element.Attribute("Update") == "master.game.json"))
        {
            project.Root.Add(new XElement(ns + "ItemGroup", new XElement(ns + "None", new XAttribute("Update", "master.game.json"),
                new XElement(ns + "CopyToOutputDirectory", "PreserveNewest"), new XElement(ns + "CopyToPublishDirectory", "PreserveNewest"))));
            project.Save(projectPath);
        }
    }
}
