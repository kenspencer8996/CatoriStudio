using System.IO;
namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
public static class DataRootRuntimeGeneration
{
    public static string Prepare(string template)
    {
        const string original = "string root = Path.GetFullPath(AppContext.BaseDirectory);";
        if (!template.Contains(original, StringComparison.Ordinal))
        {
            throw new InvalidDataException("Runtime template must expose the supported data-root resolution point.");
        }
        template = template.Replace(original, "string root = Path.GetFullPath(@\"C:\\CatoriData\");", StringComparison.Ordinal);
        template = template.Replace("public static void Initialize()\n    {", "public static void Initialize()\n    {\n        InstallData();", StringComparison.Ordinal);
        const string installation = """
            private static void InstallData()
            {
                string deployment = Path.GetFullPath(AppContext.BaseDirectory);
                string manifest = Path.Combine(deployment, "Images", "deployment-assets.json");
                if (File.Exists(manifest))
                {
                    foreach (string relative in JsonSerializer.Deserialize<string[]>(File.ReadAllText(manifest)) ?? Array.Empty<string>())
                    {
                        string source = Path.GetFullPath(Path.Combine(deployment, relative));
                        if (!source.StartsWith(deployment.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidDataException("Asset escapes its deployment folder.");
                        }
                        string target = Resolve(relative);
                        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                        if (!File.Exists(target))
                        {
                            File.Copy(source, target);
                        }
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(Resolve("Images/deployment-assets.json"))!);
                    File.Copy(manifest, Resolve("Images/deployment-assets.json"), true);
                }
                string configuration = Path.Combine(deployment, "master.game.json");
                if (File.Exists(configuration) && !File.Exists(Resolve("master.game.json")))
                {
                    File.Copy(configuration, Resolve("master.game.json"));
                }
            }

        """;
        return template.Replace("    public static string Resolve(string relativePath)", installation + "    public static string Resolve(string relativePath)", StringComparison.Ordinal);
    }
}
