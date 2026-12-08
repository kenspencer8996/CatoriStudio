using System.Windows;
using System.Windows.Threading;

namespace ViewDesignerTool;

public partial class App : Application
{
    public App()
    {
        CatoriInterfaces.CatoriDataPaths.Root = CatoriInterfaces.CatoriDataPaths.StudioRoot;
        CatoriInterfaces.Parts.Part3DCatalog.Current = new Catori.Studio.Dev.Data.Data.StudioPart3DCatalog();
        System.IO.Directory.CreateDirectory(CatoriInterfaces.CatoriDataPaths.StudioRoot);
        StudioFileLogger.Initialize();
        CatoriUCLibrary.Objects.Economy.EconomyKeyboardShortcuts.Register();
        try
        {
            string configPath = System.IO.Path.Combine(CatoriInterfaces.CatoriDataPaths.StudioRoot, "appsettings.json");
            using var config = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(configPath));
            if (config.RootElement.TryGetProperty("LogKeyframeExecution", out var enabled) && enabled.ValueKind == System.Text.Json.JsonValueKind.True)
            {
                Catori.Studio.Dev.UserControls.Controllers.Helpers.KeyframeExecutionLog.Write = StudioFileLogger.Write;
            }
        }
        catch (Exception exception)
        {
            StudioFileLogger.Write($"Keyframe logging configuration: {exception.Message}");
        }
        AppDomain.CurrentDomain.UnhandledException += CurrentDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += TaskSchedulerUnobservedTaskException;
        DispatcherUnhandledException += ApplicationDispatcherUnhandledException;
        Startup += ApplicationStartup;
        Activated += ApplicationActivated;
        Exit += ApplicationExit;
        Studio.Common.GameTimer.Start();

    }

    private static void CurrentDomainUnhandledException(
        object sender,
        UnhandledExceptionEventArgs e
    )
    {
        if (e.ExceptionObject is Exception exception)
        {
            StudioFileLogger.WriteException("AppDomain", exception);
        }
        else
        {
            StudioFileLogger.Write(
                $"UNHANDLED EXCEPTION (AppDomain): {e.ExceptionObject}"
            );
        }
        StudioFileLogger.Write($"AppDomain terminating: {e.IsTerminating}");
    }

    private static void TaskSchedulerUnobservedTaskException(
        object? sender,
        UnobservedTaskExceptionEventArgs e
    )
    {
        StudioFileLogger.WriteException("TaskScheduler", e.Exception);
    }

    private static void ApplicationDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e
    )
    {
        StudioFileLogger.WriteException("WPF Dispatcher", e.Exception);
    }

    private static void ApplicationStartup(object sender, StartupEventArgs e)
    {
        StudioFileLogger.Write("WPF application startup event reached.");
    }

    private static void ApplicationActivated(object? sender, EventArgs e)
    {
        StudioFileLogger.Write("Studio main window activated.");
    }

    private static void ApplicationExit(object sender, ExitEventArgs e)
    {
        StudioFileLogger.Write($"Studio exiting with code {e.ApplicationExitCode}.");
    }
}

