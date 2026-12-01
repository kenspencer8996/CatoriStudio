using System.IO;
using System.Text;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public sealed class GenerationRunLog : IDisposable
{
    [ThreadStatic]
    private static GenerationRunLog? _current;
    public static GenerationRunLog? Current => _current;
    public static string? LastLogPath { get; private set; }
    private readonly HashSet<long> _locations = [];
    private readonly HashSet<Exception> _exceptions = new(ReferenceEqualityComparer.Instance);
    private readonly List<string> _errors = [];
    private readonly List<string> _warnings = [];
    private readonly DateTimeOffset _started = DateTimeOffset.Now;
    private string _location = "Unknown location";
    private int _files;
    private bool _disposed;
    public string LogPath { get; }

    private GenerationRunLog()
    {
        LogPath = Path.Combine(@"C:\Logs\Studio.Dev", $"Generate-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.log");
        LastLogPath = LogPath;
    }

    public static GenerationRunLog? Begin()
    {
        if (_current != null)
            return null;
        _current = new GenerationRunLog();
        return _current;
    }

    public void View(long id, string name)
    {
        _locations.Add(id);
        _location = name;
    }

    public void FilesWritten(int count)
    {
        _files += count;
    }
    public void WriteInfo(string message)
    {
        _warnings.Add($"{message}");
    }

    public void Warning(string message)
    {
        _warnings.Add($"{_location}: {message}");
    }

    public void Error(string context, Exception exception)
    {
        if (!_exceptions.Add(exception))
            return;
        string Field(string key) => exception.Data[key]?.ToString() ?? "Not available";
        _errors.Add($"{_location} / {Field("ItemName")} / Item {Field("ItemId")}\n"
            + $"Template: {Field("Template")}\nOutput: {Field("Output")}\n"
            + $"Error: {exception.GetType().FullName}\nMessage: {exception.Message}\n"
            + $"Log: {LogPath}\nContext: {context}\n\nFull exception:\n{exception}");
    }

    public string Summary()
    {
        var text = new StringBuilder();
        text.AppendLine(_errors.Count > 0 ? "Generation completed with errors."
            : _warnings.Count > 0 ? "Generation completed with warnings." : "Generation completed successfully.");
        text.AppendLine();
        text.AppendLine($"Views processed: {_locations.Count,3}");
        text.AppendLine($"Files generated:     {_files,3}");
        text.AppendLine($"Warnings:            {_warnings.Count,3}");
        text.AppendLine($"Errors:              {_errors.Count,3}");
        text.AppendLine($"\nStarted: {_started:O}\nFinished: {DateTimeOffset.Now:O}\nLog: {LogPath}");
        text.AppendLine("\n## ERRORS\n");
        text.AppendLine(_errors.Count == 0 ? "None." : string.Join("\n\n", _errors));
        text.AppendLine("\n## WARNINGS\n");
        text.AppendLine(_warnings.Count == 0 ? "None." : string.Join("\n", _warnings));
        return text.ToString();
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.WriteAllText(LogPath, Summary());
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine(Summary());
            System.Diagnostics.Debug.WriteLine($"Unable to write generation summary: {exception}");
        }
        finally
        {
            _current = null;
        }
    }
}
