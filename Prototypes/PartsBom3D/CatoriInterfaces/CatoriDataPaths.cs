using System;
using System.IO;
namespace CatoriInterfaces;
public static class CatoriDataPaths
{
    public const string StudioRoot = @"C:\StudioData";
    public const string GameRoot = @"C:\CatoriData";
    public static string Root
    {
        get;
        set;
    } = GameRoot;
    public static string Models => Path.Combine(Root, "Models");
    public static string Keyframes => Path.Combine(Root, "KeyframeDefinitions");
    public static string Groups => Path.Combine(StudioRoot, "Groups");
    public static string Resolve(string relative)
    {
        if (Path.IsPathRooted(relative))
        {
            throw new ArgumentException("A relative data path is required.", nameof(relative));
        }
        string prefix = Path.GetFullPath(Root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string path = Path.GetFullPath(Path.Combine(prefix, relative));
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Data path escapes its root.", nameof(relative));
        }
        return path;
    }
}
