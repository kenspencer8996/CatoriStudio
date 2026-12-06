using Microsoft.Data.Sqlite;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ViewDesignerTool;

internal static class StudioFileLogger
{
    private static readonly object SyncRoot = new();
    private static readonly string SessionLogFilePath = StudioLogFiles.CreateSessionPath(@"C:\StudioData\Logs");

    public static string LogFilePath => SessionLogFilePath;

    public static void Initialize()
    {
        Write("Studio process starting.");
        foreach (string failure in StudioLogFiles.DeleteExpiredLogs(Path.GetDirectoryName(LogFilePath)!, DateTime.UtcNow))
        {
            Write(failure);
        }
        Write($"Process: {Environment.ProcessPath ?? "Unknown"}");
        Write($"Base directory: {AppContext.BaseDirectory}");
        Write($"Working directory: {Environment.CurrentDirectory}");
        Write($"Arguments: {string.Join(" ", Environment.GetCommandLineArgs().Skip(1))}");
        Write($"Runtime: {RuntimeInformation.FrameworkDescription}");
        Write($"Operating system: {RuntimeInformation.OSDescription}");
        Write($"64-bit process: {Environment.Is64BitProcess}");
    }

    public static void Write(string message)
    {
        try
        {
            string entry = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} "
                + $"[{Environment.CurrentManagedThreadId}] {message}{Environment.NewLine}";
            lock (SyncRoot)
            {
                string path = LogFilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.AppendAllText(path, entry, Encoding.UTF8);
            }
        }
        catch
        {
            // Logging must never prevent Studio from starting or shutting down.
        }
    }

    public static void WriteException(string source, Exception exception)
    {
        Write($"UNHANDLED EXCEPTION ({source}){Environment.NewLine}{exception}");
    }

    public static void ProbeDatabase(string? configuredPath)
    {
        Write("DATABASE PROBE START");
        Write($"Configured database path: '{configuredPath ?? "<null>"}'");
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            Write("Database probe stopped: the configured path is empty.");
            return;
        }
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(configuredPath);
            Write($"Full database path: '{fullPath}'");
        }
        catch (Exception exception)
        {
            WriteException("Database path normalization", exception);
            return;
        }
        string? folder = Path.GetDirectoryName(fullPath);
        Write($"Database file exists: {File.Exists(fullPath)}");
        Write($"Database folder: '{folder ?? "<null>"}'");
        Write($"Database folder exists: {folder != null && Directory.Exists(folder)}");
        if (File.Exists(fullPath))
        {
            FileInfo information = new(fullPath);
            Write($"Database length: {information.Length} bytes");
            Write($"Database attributes: {information.Attributes}");
            TryDirectFileRead(fullPath);
        }
        if (folder != null && Directory.Exists(folder))
        {
            TryFolderWrite(folder);
        }
        TrySqliteOpen(fullPath, SqliteOpenMode.ReadOnly, "read-only");
        TrySqliteOpen(fullPath, SqliteOpenMode.ReadWrite, "read/write");
        Write("DATABASE PROBE END");
    }

    private static void TryDirectFileRead(string path)
    {
        try
        {
            using FileStream stream = new(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete
            );
            Span<byte> header = stackalloc byte[16];
            int bytesRead = stream.Read(header);
            string headerText = Encoding.ASCII.GetString(header[..bytesRead]);
            Write($"Direct file read succeeded. Header: '{headerText}'");
        }
        catch (Exception exception)
        {
            WriteException("Direct database file read", exception);
        }
    }

    private static void TryFolderWrite(string folder)
    {
        string probePath = Path.Combine(
            folder,
            $".catori-write-probe-{Environment.ProcessId}.tmp"
        );
        try
        {
            File.WriteAllText(probePath, "Catori Studio database write probe");
            File.Delete(probePath);
            Write("Database folder write/delete probe succeeded.");
        }
        catch (Exception exception)
        {
            WriteException("Database folder write/delete probe", exception);
            try
            {
                if (File.Exists(probePath))
                {
                    File.Delete(probePath);
                }
            }
            catch
            {
            }
        }
    }

    private static void TrySqliteOpen(
        string path,
        SqliteOpenMode mode,
        string description
    )
    {
        try
        {
            string connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Mode = mode,
                Cache = SqliteCacheMode.Private,
                Pooling = false,
                ForeignKeys = true,
            }.ToString();
            using SqliteConnection connection = new(connectionString);
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT sqlite_version();";
            object? version = command.ExecuteScalar();
            Write($"SQLite {description} open succeeded. SQLite version: {version}");
        }
        catch (Exception exception)
        {
            WriteException($"SQLite {description} open", exception);
        }
    }

}
