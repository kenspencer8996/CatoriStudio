using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using CatoriInterfaces.AvatarOutfits;
using CatoriUCLibrary.Objects.Outfits;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class StoreGarmentAssetExporter
{
    public static string Export(string definitionPath, string gameFolder)
    {
        AvatarOutfit outfit = JsonSerializer.Deserialize<AvatarOutfit>(File.ReadAllText(definitionPath), AvatarWardrobeStore.JsonOptions)
            ?? throw new InvalidDataException("Store garment definition is empty.");
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(definitionPath))))[..16];
        string relativeFolder = Path.Combine("Assets", "Wardrobe", key);
        string destination = Path.Combine(gameFolder, relativeFolder);
        var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string Prepare(string source)
        {
            if (string.IsNullOrWhiteSpace(source))
            {
                return "";
            }
            string absolute = Path.IsPathRooted(source) ? source
                : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(definitionPath)!, source));
            if (!File.Exists(absolute))
            {
                throw new FileNotFoundException("Missing garment artwork.", absolute);
            }
            if (!sources.TryGetValue(absolute, out string? target))
            {
                string filename = $"{sources.Count:000}-{Path.GetFileName(absolute)}";
                target = Path.Combine(relativeFolder, filename);
                sources.Add(absolute, target);
            }
            return target;
        }
        outfit.ThumbnailImage = Prepare(outfit.ThumbnailImage);
        foreach (AvatarGarment garment in outfit.Garments)
        {
            garment.ThumbnailImage = Prepare(garment.ThumbnailImage);
            foreach (AvatarClothingLayer layer in garment.Layers)
            {
                layer.ImagePath = Prepare(layer.ImagePath);
            }
        }
        string json = JsonSerializer.Serialize(outfit, AvatarWardrobeStore.JsonOptions);
        Directory.CreateDirectory(destination);
        foreach (var source in sources)
        {
            File.Copy(source.Key, Path.Combine(gameFolder, source.Value), true);
        }
        File.WriteAllText(Path.Combine(destination, "outfit.json"), json);
        string? projectPath = Directory.EnumerateFiles(gameFolder, "*.csproj").SingleOrDefault();
        if (projectPath == null)
        {
            throw new FileNotFoundException("Select a game project folder containing its .csproj to package store garments.");
        }
        XDocument project = XDocument.Load(projectPath);
        XNamespace ns = project.Root!.Name.Namespace;
        const string glob = "Assets\\Wardrobe\\**\\*";
        if (!project.Descendants(ns + "None").Any(item => (string?)item.Attribute("Update") == glob))
        {
            project.Root.Add(new XElement(ns + "ItemGroup",
                new XElement(ns + "None", new XAttribute("Update", glob),
                    new XElement(ns + "CopyToOutputDirectory", "PreserveNewest"),
                    new XElement(ns + "CopyToPublishDirectory", "PreserveNewest"))));
            project.Save(projectPath);
        }
        return json;
    }
}
