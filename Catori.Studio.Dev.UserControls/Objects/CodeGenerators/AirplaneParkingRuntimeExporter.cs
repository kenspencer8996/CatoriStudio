using System.IO;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class AirplaneParkingRuntimeExporter
{
    public static void Ensure(string libraryFolder)
    {
        string path = Path.Combine(libraryFolder, "Views", "Airplane", "AirplaneUC.xaml.cs");
        string source = File.ReadAllText(path);
        foreach (var pair in new[] { ("public Task SetPilotAsync(", "RememberBoardedPilot(person);"), ("public async Task SetPassengerAsync(", "RememberBoardedPassenger(person);") })
        {
            int start = source.IndexOf(pair.Item1, StringComparison.Ordinal);
            int guard = start < 0 ? -1 : source.IndexOf("ArgumentNullException.ThrowIfNull(person);", start, StringComparison.Ordinal);
            if (guard < 0)
            {
                throw new InvalidOperationException("Cannot locate airplane boarding to preserve the original occupants.");
            }
            int insert = guard + "ArgumentNullException.ThrowIfNull(person);".Length;
            if (!source[insert..Math.Min(source.Length, insert + 120)].Contains(pair.Item2, StringComparison.Ordinal))
            {
                source = source.Insert(insert, Environment.NewLine + "        " + pair.Item2);
            }
        }
        if (source != File.ReadAllText(path))
        {
            GeneratedFileWriter.Write(path, source);
        }
    }
}
