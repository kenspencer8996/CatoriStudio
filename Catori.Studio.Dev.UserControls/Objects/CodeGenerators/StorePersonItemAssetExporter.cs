using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using CatoriUCLibrary.Objects.PersonItems;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class StorePersonItemAssetExporter
{
    public static string Export(string definitionPath, string gameFolder)
    {
        PersonItem root = JsonSerializer.Deserialize<PersonItem>(File.ReadAllText(definitionPath))
            ?? throw new InvalidDataException("The person item definition is empty.");
        return ExportItem(root, definitionPath, gameFolder);
    }

    public static string ExportImage(string imagePath, string itemName, string gameFolder)
    {
        return ExportItem(new PersonItem { ItemName = itemName, ImagePath = imagePath }, imagePath, gameFolder);
    }

    private static string ExportItem(PersonItem root, string definitionPath, string gameFolder)
    {
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(definitionPath))))[..16];
        string relative = Path.Combine("Assets", "PersonItems", key);
        string destination = Path.Combine(gameFolder, relative);
        var images = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Prepare(PersonItem item)
        {
            item.IsContainer |= PlacementItemContainerPolicy.IsCatalogContainer(item.ItemName);
            if (!string.IsNullOrWhiteSpace(item.ImagePath))
            {
                string source = Path.IsPathRooted(item.ImagePath) ? item.ImagePath
                    : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(definitionPath)!, item.ImagePath));
                source = LegacySpriteImageSource.Resolve(source);
                if (!File.Exists(source))
                {
                    throw new FileNotFoundException("Missing person item image.", source);
                }
                if (!images.TryGetValue(source, out string? path))
                {
                    path = Path.Combine(relative, $"{images.Count:000}-{Path.GetFileName(source)}");
                    images.Add(source, path);
                }
                item.ImagePath = path;
            }
            foreach (PersonItem child in item.Contents.Items)
            {
                Prepare(child);
            }
        }
        Prepare(root);
        Directory.CreateDirectory(destination);
        foreach (var image in images)
        {
            File.Copy(image.Key, Path.Combine(gameFolder, image.Value), true);
        }
        string json = JsonSerializer.Serialize(root);
        File.WriteAllText(Path.Combine(destination, "item.json"), json);
        string projectPath = Directory.EnumerateFiles(gameFolder, "*.csproj").Single();
        XDocument project = XDocument.Load(projectPath);
        XNamespace ns = project.Root!.Name.Namespace;
        const string glob = "Assets\\PersonItems\\**\\*";
        if (!project.Descendants(ns + "None").Any(node => (string?)node.Attribute("Update") == glob))
        {
            project.Root.Add(new XElement(ns + "ItemGroup", new XElement(ns + "None", new XAttribute("Update", glob),
                new XElement(ns + "CopyToOutputDirectory", "PreserveNewest"), new XElement(ns + "CopyToPublishDirectory", "PreserveNewest"))));
            project.Save(projectPath);
        }
        return json;
    }
}

