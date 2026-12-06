using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class AirplaneBoardingRuntimeExporter
{
    public static void Apply(string libraryFolder)
    {
        string file = Path.Combine(libraryFolder, "Views", "Airplane", "AirplaneUC.xaml.cs");
        if (!File.Exists(file))
        {
            return;
        }
        string source = File.ReadAllText(file);
        string newline = source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        const string oldTrigger = "                    StartTaxiAsync();";
        if (!source.Contains(oldTrigger, StringComparison.Ordinal))
        {
            return;
        }
        const string anchor = "                person.Visibility = Visibility.Collapsed;";
        if (!source.Contains(anchor, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Airplane boarding completion could not be located.");
        }
        source = source.Replace(oldTrigger + newline, string.Empty, StringComparison.Ordinal);
        string ready = string.Join(newline,
            "                if (HasPilot && HasPassenger)",
            "                {",
            "                    await StartTaxiAsync();",
            "                }");
        source = source.Replace(anchor, anchor + newline + ready, StringComparison.Ordinal);
        File.WriteAllText(file, source);
    }
}
