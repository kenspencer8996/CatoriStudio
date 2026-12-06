using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

/// <summary>Packages generator inputs before they can enter runtime output.</summary>
public sealed class GenerationAssetPackager
{
    private readonly string _projectFolder;
    private readonly string[] _sourceFolders;
    private readonly Dictionary<string, string> _sources = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".ico", ".webp", ".svg"
    };

    public GenerationAssetPackager(string projectFolder, params string[] sourceFolders)
    {
        _projectFolder = Path.GetFullPath(projectFolder);
        _sourceFolders = sourceFolders.Where(Directory.Exists).Prepend(_projectFolder).Distinct().ToArray();
    }

    public string PrepareValue(string value, string? sourceFolder = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }
        string trimmed = value.Trim();
        if (trimmed.StartsWith('{') || trimmed.StartsWith('['))
        {
            JsonNode? json;
            try
            {
                json = JsonNode.Parse(value);
            }
            catch (JsonException)
            {
                return value;
            }
            return PrepareJson(json, sourceFolder)?.ToJsonString() ?? "null";
        }
        if (ImageExtensions.Contains(Path.GetExtension(value)))
        {
            return CopyImage(value, sourceFolder);
        }
        if (Path.IsPathRooted(value) || value.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            string dependency = value.StartsWith("file:", StringComparison.OrdinalIgnoreCase) ? new Uri(value).LocalPath : value;
            if (Directory.Exists(dependency))
            {
                return CopyImageDirectory(dependency);
            }
            if (File.Exists(dependency))
            {
                return CopyResource(dependency);
            }
            throw new InvalidDataException($"External runtime dependency must be explicitly packaged: {value}");
        }
        if (Regex.IsMatch(value, @"\b[A-Za-z]:[\\/]"))
        {
            throw new InvalidDataException("An embedded absolute path must be explicitly packaged: " + value);
        }
        return value;
    }

    private JsonNode? PrepareJson(JsonNode? node, string? sourceFolder)
    {
        if (node is JsonObject obj)
        {
            foreach (string key in obj.Select(pair => pair.Key).ToArray())
            {
                if (key.Equals("Description", StringComparison.OrdinalIgnoreCase)
                    && obj[key] is JsonValue description && description.TryGetValue<string>(out string? text))
                {
                    obj[key] = Regex.Replace(text, @"\b[A-Za-z]:[\\/][^\r\n""<>]+", "[authoring path]");
                }
                JsonNode? prepared = PrepareJson(obj[key], sourceFolder);
                if (!ReferenceEquals(prepared, obj[key]))
                {
                    obj[key] = prepared;
                }
            }
        }
        else if (node is JsonArray array)
        {
            for (int index = 0; index < array.Count; index++)
            {
                JsonNode? prepared = PrepareJson(array[index], sourceFolder);
                if (!ReferenceEquals(prepared, array[index]))
                {
                    array[index] = prepared;
                }
            }
        }
        else if (node is JsonValue scalar && scalar.TryGetValue<string>(out string? text))
        {
            return JsonValue.Create(PrepareValue(text, sourceFolder));
        }
        return node;
    }

    public string PrepareXaml(string text)
    {
        XDocument document = XDocument.Parse(text, LoadOptions.PreserveWhitespace);
        foreach (XAttribute attribute in document.Descendants().Attributes().ToArray())
        {
            string value = attribute.Value;
            if (value.StartsWith("{}", StringComparison.Ordinal))
            {
                attribute.Value = "{}" + PrepareValue(value[2..]);
            }
            else if (!value.StartsWith('{'))
            {
                string prepared = PrepareValue(value);
                // WPF resolves ordinary relative image URIs against the XAML location.
                if (prepared.StartsWith("Images/", StringComparison.Ordinal) || prepared.StartsWith("Resources/", StringComparison.Ordinal))
                {
                    if (attribute.Name.LocalName is "Source" or "ImageSource" or "UriSource")
                    {
                        document.Root!.SetAttributeValue(XNamespace.Xmlns + "generatedDeployment", "clr-namespace:Catori.Generated");
                        attribute.Value = "{generatedDeployment:GeneratedRuntimePath " + prepared + "}";
                    }
                    else
                    {
                        document.Root!.SetAttributeValue(XNamespace.Xmlns + "generatedDeployment", "clr-namespace:Catori.Generated");
                        attribute.Value = "{generatedDeployment:GeneratedRuntimePath " + prepared + "}";
                    }
                }
                else
                {
                    attribute.Value = prepared;
                }
            }
        }
        return document.ToString(SaveOptions.DisableFormatting);
    }

    public string PrepareCSharp(string text)
    {
        // Templates use ordinary/verbatim literals. Comments are retained untouched.
        return Regex.Replace(text, "//[^\\r\\n]*|/\\*[\\s\\S]*?\\*/|@\"(?:[^\"]|\"\")*\"|\"(?:[^\"\\\\]|\\\\.)*\"", match =>
        {
            string token = match.Value;
            if (token.StartsWith("//") || token.StartsWith("/*"))
            {
                return token;
            }
            string value = token.StartsWith('@') ? token[2..^1].Replace("\"\"", "\"")
                : JsonSerializer.Deserialize<string>(token) ?? string.Empty;
            string prepared = PrepareValue(value);
            string literal = JsonSerializer.Serialize(prepared);
            return prepared.StartsWith("Images/", StringComparison.Ordinal) || prepared.StartsWith("Resources/", StringComparison.Ordinal)
                ? "Catori.Generated.GeneratedDeploymentRuntime.Resolve(" + literal + ")" : literal;
        });
    }

    public string CopyImage(string reference, string? sourceFolder = null)
    {
        string path = reference;
        const string siteOrigin = "pack://siteoforigin:,,,/";
        const string applicationOrigin = "pack://application:,,,/";
        if (path.StartsWith(siteOrigin, StringComparison.OrdinalIgnoreCase))
        {
            path = path[siteOrigin.Length..];
        }
        else if (path.StartsWith(applicationOrigin, StringComparison.OrdinalIgnoreCase) && !path.Contains(";component/", StringComparison.OrdinalIgnoreCase))
        {
            path = path[applicationOrigin.Length..];
        }
        else if (path.StartsWith("pack:", StringComparison.OrdinalIgnoreCase) || path.Contains(";component/", StringComparison.OrdinalIgnoreCase))
        {
            // Assembly resources must be resolved by the deployment dependency audit.
            return reference;
        }
        else if (path.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            path = new Uri(path).LocalPath;
        }
        if (path.StartsWith("/Images/", StringComparison.OrdinalIgnoreCase))
        {
            path = path.TrimStart('/');
        }
        string? source = Path.IsPathRooted(path) ? path : new[] { sourceFolder }
            .Concat(_sourceFolders).Where(folder => !string.IsNullOrWhiteSpace(folder))
            .SelectMany(folder => new[]
            {
                Path.GetFullPath(Path.Combine(folder!, path)),
                Path.GetFullPath(Path.Combine(folder!, "Images", path))
            }).FirstOrDefault(File.Exists);
        if (source != null)
        {
            source = LegacySpriteImageSource.Resolve(source);
        }
        if (source == null || !File.Exists(source))
        {
            throw new FileNotFoundException($"Image referenced by generated output was not found: {reference}", source ?? reference);
        }
        source = Path.GetFullPath(source);
        if (_sources.TryGetValue(source, out string? existing))
        {
            return existing;
        }
        if (Path.GetExtension(source).Equals(".obj", StringComparison.OrdinalIgnoreCase))
        {
            string model = ObjSceneAssetPackager.Copy(source, _projectFolder);
            _sources.Add(source, model);
            return model;
        }
        string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source))).ToLowerInvariant();
        string relative = "Images/" + hash + Path.GetExtension(source).ToLowerInvariant();
        string destination = Path.GetFullPath(Path.Combine(_projectFolder, relative));
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        if (!string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(source, destination, true);
        }
        _sources.Add(source, relative);
        return relative;
    }

    private string CopyResource(string source)
    {
        source = Path.GetFullPath(source);
        if (_sources.TryGetValue(source, out string? existing))
        {
            return existing;
        }
        if (Path.GetExtension(source).Equals(".obj", StringComparison.OrdinalIgnoreCase))
        {
            string model = ObjSceneAssetPackager.Copy(source, _projectFolder);
            _sources.Add(source, model);
            return model;
        }
        string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source))).ToLowerInvariant();
        string relative = "Resources/" + hash + Path.GetExtension(source).ToLowerInvariant();
        _sources.Add(source, relative);
        string destination = Path.GetFullPath(Path.Combine(_projectFolder, relative));
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
        {
            return relative;
        }
        if (Path.GetExtension(source).Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            File.WriteAllText(destination, PrepareValue(File.ReadAllText(source), Path.GetDirectoryName(source)));
        }
        else
        {
            File.Copy(source, destination, true);
        }
        return relative;
    }

    private string CopyImageDirectory(string source)
    {
        source = Path.GetFullPath(source);
        if (_sources.TryGetValue(source, out string? existing))
        {
            return existing;
        }
        string key = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(source))).ToLowerInvariant();
        string relative = "Images/Collections/" + key;
        string destination = Path.GetFullPath(Path.Combine(_projectFolder, relative));
        if (destination.StartsWith(source.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Cannot package an image directory into itself: " + source);
        }
        _sources.Add(source, relative);
        try
        {
            foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                string target = Path.Combine(destination, Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                string extension = Path.GetExtension(file);
                if (!ImageExtensions.Contains(extension) && !extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
                {
                    File.WriteAllText(target, PrepareValue(File.ReadAllText(file), Path.GetDirectoryName(file)));
                }
                else
                {
                    File.Copy(file, target, true);
                }
            }
            Directory.CreateDirectory(destination);
        }
        catch
        {
            _sources.Remove(source);
            throw;
        }
        return relative;
    }

    public void SaveManifestAndProjectItems()
    {
        string projectPath = Directory.EnumerateFiles(_projectFolder, "*.csproj").Single();
        XDocument project = XDocument.Load(projectPath);
        XNamespace ns = project.Root!.Name.Namespace;
        foreach (string glob in new[] { "Images\\**\\*", "Resources\\**\\*" })
        {
            XElement? existingContent = project.Descendants(ns + "Content").FirstOrDefault(item => (string?)item.Attribute("Include") == glob);
            if (existingContent != null)
            {
                if (glob.StartsWith("Images", StringComparison.Ordinal))
                {
                    const string exclusions = "Images\\**\\*.bat;Images\\**\\*.pdn;Images\\**\\*.txt;Images\\**\\*.bak";
                    string existingExclusions = (string?)existingContent.Attribute("Exclude") ?? string.Empty;
                    if (!existingExclusions.Contains(exclusions, StringComparison.Ordinal))
                    {
                        existingContent.SetAttributeValue("Exclude", string.IsNullOrEmpty(existingExclusions) ? exclusions : existingExclusions + ";" + exclusions);
                        project.Save(projectPath);
                    }
                }
                continue;
            }
            project.Root.Add(new XElement(ns + "ItemGroup",
                new XElement(ns + "None", new XAttribute("Remove", glob)),
                new XElement(ns + "Content", new XAttribute("Remove", glob)),
                new XElement(ns + "Content", new XAttribute("Include", glob),
                    new XAttribute("Exclude", glob.StartsWith("Images", StringComparison.Ordinal) ? "Images\\**\\*.bat;Images\\**\\*.pdn;Images\\**\\*.txt;Images\\**\\*.bak" : string.Empty),
                    new XElement(ns + "CopyToOutputDirectory", "PreserveNewest"),
                    new XElement(ns + "CopyToPublishDirectory", "PreserveNewest"))));
            project.Save(projectPath);
        }
        // Only deployment-relative paths appear in the runtime manifest.
        string manifest = Path.Combine(_projectFolder, "Images", "deployment-assets.json");
        Directory.CreateDirectory(Path.GetDirectoryName(manifest)!);
        var paths = new[] { "Images", "Resources" }.Select(folder => Path.Combine(_projectFolder, folder)).Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Where(file => Path.GetFileName(folder) == "Resources" || ImageExtensions.Contains(Path.GetExtension(file)) || Path.GetExtension(file).Equals(".json", StringComparison.OrdinalIgnoreCase)))
            .Where(path => path != manifest).Select(path => Path.GetRelativePath(_projectFolder, path).Replace('\\', '/')).Order().ToArray();
        File.WriteAllText(manifest, JsonSerializer.Serialize(paths, new JsonSerializerOptions { WriteIndented = true }));
    }
}

