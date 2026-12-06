using System.IO;
namespace Parts3D.Checks;
public static class RuntimeFixtureSources
{
    public static void CopyDependencies(string destination)
    {
        foreach (string project in new[] { "CatoriInterfaces", "CatoriShared", "CatoriUCLibrary" })
        {
            string source = Path.Combine(Environment.CurrentDirectory, project);
            if (!Directory.Exists(source))
            {
                throw new DirectoryNotFoundException("Run acceptance from the prototype solution folder: " + source);
            }
            foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(source, file);
                if (relative.Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj" or ".git"))
                {
                    continue;
                }
                string target = Path.Combine(destination, project, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, true);
            }
        }
    }
}
