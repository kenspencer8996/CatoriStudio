using System.Globalization;
using System.Text.Json;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class RevealPathActionGenerator
{
    public static string Apply(string registration, string canvasName, string targetPath, double delaySeconds, string? targetControlName = null)
    {
        if (!double.IsFinite(delaySeconds) || delaySeconds < 0)
        {
            throw new InvalidOperationException("RevealAndStartPath requires a finite, non-negative target delay.");
        }
        const string marker = "AutoStart = false,";
        if (!registration.Contains(marker, StringComparison.Ordinal) || registration.Contains("Completed =", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The path registration template cannot accept the reveal completion action.");
        }
        string target = JsonSerializer.Serialize(targetPath);
        string delay = delaySeconds.ToString("R", CultureInfo.InvariantCulture);
        string reveal = string.IsNullOrWhiteSpace(targetControlName) ? string.Empty
            : "_view." + targetControlName + ".Visibility = System.Windows.Visibility.Visible;";
        string completion = $$"""
                Completed = async completedControl =>
                {
                    if (!_sessions.TryGetValue(_view.{{canvasName}}, out var sourceSession))
                    {
                        return;
                    }
                    await System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds({{delay}}));
                    if (_sessions.TryGetValue(_view.{{canvasName}}, out var currentSession)
                        && ReferenceEquals(sourceSession, currentSession))
                    {
                        {{reveal}}
                        currentSession.StartPath({{target}});
                    }
                },
                AutoStart = false,
""";
        return registration.Replace(marker, completion, StringComparison.Ordinal);
    }
}
