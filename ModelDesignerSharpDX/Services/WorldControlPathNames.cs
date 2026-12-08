using System.Text.RegularExpressions;
namespace ModelDesignerSharpDX.Services;
public static class WorldControlPathNames
{
    public static string Prefix(string name)
    {
        string prefix = Regex.Replace(name, @"[^\p{L}\p{Nd}_]", "_");
        if (prefix.Length == 0 || !Regex.IsMatch(prefix[..1], @"[\p{L}_]"))
        {
            prefix = "_" + prefix;
        }
        return prefix;
    }
    public static string Next(string controlName, IEnumerable<string> existing)
    {
        var names = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        string prefix = Prefix(controlName) + "Path";
        int number = 1;
        while (names.Contains(prefix + number))
        {
            number++;
        }
        return prefix + number;
    }
    public static bool IsGenerated(string pathName, string ownerName, bool automatic)
    {
        return automatic && Regex.IsMatch(pathName, @"^[\p{L}_][\p{L}\p{Nd}_]*Path[1-9][0-9]*$") || pathName == ownerName + " centerline"
            || Regex.IsMatch(pathName, @"^Internal path [1-9][0-9]*$")
            || Regex.IsMatch(pathName, "^" + Regex.Escape(Prefix(ownerName)) + @"Path[1-9][0-9]*$");
    }
}
