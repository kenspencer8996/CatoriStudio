using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace Catori.Studio.Dev.UserControls.Objects;

public static class PaintNetImageEditor
{
    private static string? selectedExecutable;

    public static bool Open(Window owner, string imagePath)
    {
        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException("The item image could not be found.", imagePath);
        }
        try
        {
            Process.Start(CreateProtocolStartInfo(imagePath));
            return true;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Classic/portable installs may not register the launch protocol.
        }
        string? executable = FindExecutable();
        if (executable == null)
        {
            var picker = new OpenFileDialog
            {
                Title = "Locate Paint.NET (paintdotnet.exe)",
                Filter = "Paint.NET|paintdotnet.exe|Applications|*.exe",
                CheckFileExists = true
            };
            if (picker.ShowDialog(owner) != true)
            {
                return false;
            }
            executable = picker.FileName;
            selectedExecutable = executable;
        }
        Process.Start(CreateStartInfo(executable, imagePath));
        return true;
    }

    public static ProcessStartInfo CreateProtocolStartInfo(string imagePath)
    {
        return new ProcessStartInfo
        {
            FileName = "paintdotnet:\"" + Path.GetFullPath(imagePath) + "\"",
            UseShellExecute = true
        };
    }

    public static ProcessStartInfo CreateStartInfo(string executable, string imagePath)
    {
        var start = new ProcessStartInfo { FileName = executable, UseShellExecute = true };
        start.ArgumentList.Add(Path.GetFullPath(imagePath));
        return start;
    }

    private static string? FindExecutable()
    {
        var candidates = new List<string?>
        {
            selectedExecutable,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "paint.net", "paintdotnet.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "paint.net", "paintdotnet.exe")
        };
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            using var key = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\paintdotnet.exe");
            candidates.Add(key?.GetValue(null) as string);
        }
        return candidates.FirstOrDefault(path => !string.IsNullOrWhiteSpace(path) && File.Exists(path));
    }
}

