using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class GeneratedBuildOutputs
{
    public static int Invalidate(string startupProjectFolder)
    {
        string startup = Path.GetFullPath(startupProjectFolder);
        if (!Directory.Exists(startup) || !Directory.EnumerateFiles(startup, "*.csproj").Any())
        {
            throw new InvalidOperationException("The generated startup project folder could not be verified: " + startup);
        }
        string root = Directory.GetParent(startup)!.FullName;
        int count = 0;
        foreach (string project in Directory.EnumerateDirectories(root))
        {
            if ((File.GetAttributes(project) & FileAttributes.ReparsePoint) != 0
                || !Directory.EnumerateFiles(project, "*.csproj").Any())
            {
                continue;
            }
            foreach (string name in new[] { "bin", "obj" })
            {
                string folder = Path.GetFullPath(Path.Combine(project, name));
                if (!folder.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Build output is outside the generated solution.");
                }
                if (Directory.Exists(folder))
                {
                    count += ClearAssemblies(folder);
                }
            }
        }
        return count;
    }

    private static int ClearAssemblies(string folder)
    {
        if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0)
        {
            return 0;
        }
        int count = 0;
        foreach (string file in Directory.EnumerateFiles(folder))
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension is not (".dll" or ".exe" or ".pdb")
                || (File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
            {
                continue;
            }
            try
            {
                File.Delete(file);
                count++;
            }
            catch (IOException exception)
            {
                throw new IOException("Cannot clear old game build output: " + file
                    + ". Close the game or debugger, then generate again.", exception);
            }
            catch (UnauthorizedAccessException exception)
            {
                throw new IOException("Cannot clear old game build output: " + file
                    + ". Close the game or debugger and check file permissions, then generate again.", exception);
            }
        }
        foreach (string child in Directory.EnumerateDirectories(folder))
        {
            // Runtime save data and authored content are never build cleanup targets.
            string name = Path.GetFileName(child);
            if (name.Equals("Saves", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Images", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Components", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            count += ClearAssemblies(child);
        }
        return count;
    }
}
