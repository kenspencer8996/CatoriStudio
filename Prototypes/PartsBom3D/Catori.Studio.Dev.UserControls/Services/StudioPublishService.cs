using System.Diagnostics;
using System.IO;

namespace Catori.Studio.Dev.UserControls.Services;

public static class StudioPublishService
{
    public const string DefaultProjectFile = @"C:\Development\Gaming\CatoriApp2027\CatoriApp2027.App\CatoriApp2027.App.csproj";
    public const string DefaultOutputFolder = @"C:\CatoriDeploy";

    public static async Task<string> PublishAsync(string projectFile, string outputFolder, IProgress<string>? progress = null)
    {
        projectFile = Path.GetFullPath(projectFile);
        outputFolder = Path.GetFullPath(outputFolder);
        string logFolder = Path.Combine(AppContext.BaseDirectory, "Logs");
        Directory.CreateDirectory(logFolder);
        string log = Path.Combine(logFolder, $"StudioPublish-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.log");
        string staging = Path.Combine(Path.GetTempPath(), "CatoriStudioPublish-" + Guid.NewGuid().ToString("N"));
        bool preserveStaging = false;
        Directory.CreateDirectory(staging);
        await File.WriteAllTextAsync(log, $"Project: {projectFile}\nDestination: {outputFolder}\nRelease / win-x64 / self-contained\n");
        try
        {
            if (!File.Exists(projectFile))
            {
                throw new FileNotFoundException("Game project to publish was not found.", projectFile);
            }
            Catori.Studio.Dev.UserControls.Objects.CodeGenerators.EconomyConfigurationExporter.Export(Path.GetDirectoryName(projectFile)!);
            progress?.Report("Publishing game: Release, Windows x64, self-contained...");
            using Process process = Process.Start(StudioPublishCommand.Create(projectFile, staging))
                ?? throw new InvalidOperationException("dotnet publish could not be started.");
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            await File.AppendAllTextAsync(log, await stdout + Environment.NewLine + await stderr);
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"dotnet publish failed with exit code {process.ExitCode}. See {log}");
            }
            progress?.Report("Copying and verifying images and runtime resources...");
            await Task.Run(() => StudioPublishResources.Prepare(projectFile, staging));
            progress?.Report("Updating " + outputFolder + "...");
            await Task.Run(() => StudioPublishFileCopier.Deploy(staging, outputFolder));
            await File.AppendAllTextAsync(log, "Publish completed successfully. Existing saves were preserved.\n");
            return log;
        }
        catch (Exception exception)
        {
            if (exception.Data["PublishRecoveryFolder"] is string recoveryFolder)
            {
                preserveStaging = true;
                await File.AppendAllTextAsync(log, "Recovery backups preserved in " + recoveryFolder + Environment.NewLine);
            }
            await File.AppendAllTextAsync(log, exception + Environment.NewLine);
            exception.Data["PublishLog"] = log;
            throw;
        }
        finally
        {
            // Only this invocation's private staging directory is removed.
            string root = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string resolved = Path.GetFullPath(staging);
            if (!preserveStaging && resolved.StartsWith(root, StringComparison.OrdinalIgnoreCase) && Path.GetFileName(resolved).StartsWith("CatoriStudioPublish-", StringComparison.Ordinal))
            {
                try
                {
                    Directory.Delete(resolved, true);
                }
                catch (Exception cleanupFailure)
                {
                    await File.AppendAllTextAsync(log, "Publish staging cleanup failed: " + cleanupFailure + Environment.NewLine);
                }
            }
        }
    }
}
