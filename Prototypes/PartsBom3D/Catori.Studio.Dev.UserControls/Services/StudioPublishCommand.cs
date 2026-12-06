using System.Diagnostics;
using System.IO;

namespace Catori.Studio.Dev.UserControls.Services;

public static class StudioPublishCommand
{
    public static ProcessStartInfo Create(string projectFile, string outputFolder)
    {
        var command = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(Path.GetFullPath(projectFile))!,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in new[]
        {
            "publish", Path.GetFullPath(projectFile), "-c", "Release", "-r", "win-x64",
            "--self-contained", "true", "-o", Path.GetFullPath(outputFolder), "-m:1", "--nologo"
        })
        {
            command.ArgumentList.Add(argument);
        }
        return command;
    }
}
