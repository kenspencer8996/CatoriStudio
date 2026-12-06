using System.IO;

namespace Catori.Studio.Dev.UserControls.Services;

public static class StudioPublishFileCopier
{
    public static void Deploy(string publishedFolder, string outputFolder)
    {
        string[] files = Directory.GetFiles(publishedFolder, "*", SearchOption.AllDirectories);
        string backupFolder = Path.Combine(publishedFolder, ".deployment-backup");
        var applied = new List<(string Target, string? Backup)>();
        try
        {
            foreach (string file in files)
            {
                string relative = Path.GetRelativePath(publishedFolder, file);
                string target = StudioPublishResources.ContainedPath(outputFolder, relative);
                if (relative.Split(Path.DirectorySeparatorChar)[0].Equals("Saves", StringComparison.OrdinalIgnoreCase) && File.Exists(target))
                {
                    continue;
                }
                string? backup = null;
                if (File.Exists(target))
                {
                    backup = StudioPublishResources.ContainedPath(backupFolder, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
                    File.Copy(target, backup, true);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                string temporary = target + "." + Guid.NewGuid().ToString("N") + ".publish-tmp";
                try
                {
                    File.Copy(file, temporary);
                    File.Move(temporary, target, true);
                    applied.Add((target, backup));
                }
                finally
                {
                    if (File.Exists(temporary))
                    {
                        File.Delete(temporary);
                    }
                }
            }
        }
        catch (Exception publishFailure)
        {
            var failures = new List<Exception> { publishFailure };
            foreach (var entry in applied.AsEnumerable().Reverse())
            {
                try
                {
                    if (entry.Backup == null)
                    {
                        File.Delete(entry.Target);
                    }
                    else
                    {
                        File.Copy(entry.Backup, entry.Target, true);
                    }
                }
                catch (Exception rollbackFailure)
                {
                    failures.Add(rollbackFailure);
                }
            }
            var failure = new AggregateException("Publish deployment failed; previous output was restored where possible.", failures);
            if (failures.Count > 1)
            {
                failure.Data["PublishRecoveryFolder"] = backupFolder;
            }
            throw failure;
        }
    }
}
