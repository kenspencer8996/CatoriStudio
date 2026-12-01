using System.IO;
using System.Security;
using System.Text.RegularExpressions;

namespace ViewDesignerTool;

internal static class StudioLogFiles
{
    private static readonly Regex OwnedLogName = new(
        @"^CatoriStudio-\d{8}(?:-\d{6}-\d{7}-p\d+-[a-f0-9]{32})?\.log$",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public static string CreateSessionPath(string directory)
    {
        return Path.Combine(directory,
            $"CatoriStudio-{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}-p{Environment.ProcessId}-{Guid.NewGuid():N}.log");
    }

    public static List<string> DeleteExpiredLogs(string directory, DateTime utcNow)
    {
        var failures = new List<string>();
        if (!Directory.Exists(directory))
        {
            return failures;
        }
        DateTime cutoff = utcNow.AddDays(-7);
        try
        {
            foreach (string file in Directory.EnumerateFiles(directory, "CatoriStudio-*.log", SearchOption.TopDirectoryOnly))
            {
                if (!OwnedLogName.IsMatch(Path.GetFileName(file)))
                {
                    continue;
                }
                try
                {
                    if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) == 0
                        && File.GetLastWriteTimeUtc(file) < cutoff)
                    {
                        File.Delete(file);
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
                {
                    failures.Add($"Log cleanup skipped '{file}': {exception.Message}");
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            failures.Add($"Log cleanup could not read '{directory}': {exception.Message}");
        }
        return failures;
    }
}
