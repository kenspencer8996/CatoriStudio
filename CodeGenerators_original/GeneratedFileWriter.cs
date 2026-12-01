using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class GeneratedFileWriter
{
    public static void Write(string root, IReadOnlyDictionary<string, string> files)
    {
        string fullRoot = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
        var pending = new List<(string Path, string Temporary, byte[]? Original)>();
        var written = new List<(string Path, byte[]? Original)>();
        string? activeOutput = null;
        try
        {
            // Prepare every file before replacing any output. Custom files belong to the user.
            foreach (var file in files)
            {
                activeOutput = file.Key;
                string path = Path.GetFullPath(Path.Combine(root, file.Key));
                if (!path.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"Output '{file.Key}' is outside the game project.");
                if (path.EndsWith(".Custom.cs", StringComparison.OrdinalIgnoreCase) && File.Exists(path))
                    continue;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                pending.Add((path, temporary, File.Exists(path) ? File.ReadAllBytes(path) : null));
                File.WriteAllText(temporary, file.Value);
            }
            foreach (var file in pending)
            {
                activeOutput = file.Path;
                File.Move(file.Temporary, file.Path, true);
                written.Add((file.Path, file.Original));
            }
            GenerationRunLog.Current?.FilesWritten(written.Count);
        }
        catch (Exception exception)
        {
            exception.Data["Output"] = activeOutput;
            foreach (var file in written.AsEnumerable().Reverse())
            {
                if (file.Original == null)
                    File.Delete(file.Path);
                else
                    File.WriteAllBytes(file.Path, file.Original);
            }
            throw;
        }
        finally
        {
            foreach (var file in pending)
                if (File.Exists(file.Temporary))
                    File.Delete(file.Temporary);
        }
    }
}
