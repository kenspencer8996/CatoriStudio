using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class PassengerTicketRuntimeExporter
{
    public static void Ensure(string libraryFolder)
    {
        string file = Path.Combine(libraryFolder, "Views", "Airplane", "AirplaneUC.xaml.cs");
        string source = File.ReadAllText(file);
        int start = source.IndexOf("public async Task SetPassengerAsync(", StringComparison.Ordinal);
        int end = start < 0 ? -1 : source.IndexOf("public async Task ", start + 1, StringComparison.Ordinal);
        if (start < 0 || end < 0)
        {
            throw new InvalidOperationException("Cannot locate passenger boarding to hide the held ticket.");
        }
        string method = source[start..end];
        if (method.Contains("person.HideHeldTicket();", StringComparison.Ordinal))
        {
            return;
        }
        int engine = method.IndexOf("        StartEngine(", StringComparison.Ordinal);
        if (engine < 0)
        {
            throw new InvalidOperationException("Cannot locate successful passenger boarding completion.");
        }
        method = method.Insert(engine, "        person.HideHeldTicket();" + Environment.NewLine);
        GeneratedFileWriter.Write(file, source[..start] + method + source[end..]);
    }
}
