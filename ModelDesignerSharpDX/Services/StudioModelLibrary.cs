using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
namespace ModelDesignerSharpDX.Services;
public static class StudioModelLibrary
{
    public static string Import(string source)
    {
        source = Path.GetFullPath(source);
        string library = Path.Combine(CatoriInterfaces.CatoriDataPaths.StudioRoot, "Models");
        if (source.StartsWith(library + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return source;
        }
        string key = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(source))).ToLowerInvariant();
        string directory = Path.Combine(library, key);
        Directory.CreateDirectory(directory);
        string destination = Path.Combine(directory, Path.GetFileName(source));
        var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Copy(string file)
        {
            file = Path.GetFullPath(file);
            string relative = Path.GetRelativePath(Path.GetDirectoryName(source)!, file);
            if (relative.StartsWith("..") || Path.IsPathRooted(relative))
            {
                throw new InvalidDataException("Model dependency must reside within its model directory: " + file);
            }
            if (!files.Add(file))
            {
                return;
            }
            string target = Path.Combine(directory, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, true);
            if (Path.GetExtension(file).Equals(".obj", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string line in File.ReadLines(file).Where(line => line.TrimStart().StartsWith("mtllib ", StringComparison.OrdinalIgnoreCase)))
                {
                    Copy(Path.Combine(Path.GetDirectoryName(file)!, line.Trim()[7..].Trim()));
                }
            }
            else if (Path.GetExtension(file).Equals(".mtl", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string line in File.ReadLines(file).Where(line => Regex.IsMatch(line.TrimStart(), @"^(map_\w+|bump|disp|decal)\s", RegexOptions.IgnoreCase)))
                {
                    string value = Regex.Replace(line.Trim(), @"^\S+\s+", "");
                    if (value.StartsWith('-'))
                    {
                        value = value.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1];
                    }
                    Copy(Path.Combine(Path.GetDirectoryName(file)!, value));
                }
            }
        }
        Copy(source);
        foreach (string suffix in new[] { ".actions.json" })
        {
            string sidecar = Path.ChangeExtension(source, suffix);
            if (File.Exists(sidecar))
            {
                Copy(sidecar);
            }
        }
        return destination;
    }
}
