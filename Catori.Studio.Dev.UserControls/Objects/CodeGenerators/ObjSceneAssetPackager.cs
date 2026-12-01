using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class ObjSceneAssetPackager
{
    public static string Copy(string source, string projectFolder)
    {
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(source)))).ToLowerInvariant();
        string relative = "Resources/Models/" + key;
        string folder = Path.Combine(projectFolder, relative);
        Directory.CreateDirectory(folder);
        var lines = File.ReadAllLines(source);
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            if (!Regex.IsMatch(line, @"^mtllib\s+", RegexOptions.IgnoreCase))
            {
                continue;
            }
            string reference = line[6..].Trim();
            string directory = Path.GetDirectoryName(source)!;
            string[] materials = File.Exists(Path.Combine(directory, reference.Trim('"')))
                ? new[] { reference.Trim('"') }
                : Regex.Matches(reference, "\"[^\"]+\"|\\S+").Select(match => match.Value.Trim('"')).ToArray();
            lines[index] = "mtllib " + string.Join(" ", materials.Select(material => CopyMaterial(Path.GetFullPath(Path.Combine(directory, material)), folder)));
        }
        File.WriteAllLines(Path.Combine(folder, "scene.obj"), lines);
        return relative + "/scene.obj";
    }

    private static string CopyMaterial(string source, string folder)
    {
        if (!File.Exists(source))
        {
            throw new InvalidDataException("OBJ material file was not found: " + source);
        }
        string name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(source)))).ToLowerInvariant() + ".mtl";
        var lines = File.ReadAllLines(source);
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            int separator = line.IndexOfAny(new[] { ' ', '\t' });
            if (separator < 0)
            {
                continue;
            }
            string command = line[..separator];
            if (!command.StartsWith("map_", StringComparison.OrdinalIgnoreCase)
                && !new[] { "bump", "disp", "decal", "norm", "refl" }.Contains(command, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }
            string arguments = line[(separator + 1)..].Trim();
            string texture = TextureReference(arguments, out string options);
            string dependency = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, texture));
            if (!File.Exists(dependency))
            {
                throw new InvalidDataException("OBJ texture was not found: " + dependency);
            }
            string packaged = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(dependency))).ToLowerInvariant() + Path.GetExtension(dependency).ToLowerInvariant();
            File.Copy(dependency, Path.Combine(folder, packaged), true);
            lines[index] = command + " " + options + packaged;
        }
        File.WriteAllLines(Path.Combine(folder, name), lines);
        return name;
    }

    private static string TextureReference(string arguments, out string options)
    {
        var tokens = Regex.Matches(arguments, "\"[^\"]+\"|\\S+");
        int index = 0;
        while (index < tokens.Count && tokens[index].Value.StartsWith('-'))
        {
            string option = tokens[index++].Value;
            int count = option switch
            {
                "-mm" => 2,
                "-o" or "-s" or "-t" => 3,
                "-blendu" or "-blendv" or "-cc" or "-clamp" or "-boost" or "-texres" or "-bm" or "-imfchan" or "-type" or "-colorspace" => 1,
                _ => throw new InvalidDataException("Unsupported OBJ texture option: " + option)
            };
            for (int value = 0; value < count && index < tokens.Count; value++)
            {
                if (option is "-o" or "-s" or "-t"
                    && !double.TryParse(tokens[index].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _))
                {
                    break;
                }
                index++;
            }
        }
        if (index >= tokens.Count)
        {
            throw new InvalidDataException("OBJ texture filename is missing.");
        }
        int start = tokens[index].Index;
        options = arguments[..start];
        return arguments[start..].Trim().Trim('"');
    }
}
