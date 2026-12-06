using System.Windows.Threading;
using ModelDesignerSharpDX.InternalPaths;
namespace ControlInternalPathDesigner;
public static class InternalPathClockChecks
{
    public static void Run(ControlInternalPathEditorUC editor, Action<bool, string> check)
    {
        var definition = editor.Controller.Capture();
        foreach (var step in definition.Sequences[0].Steps)
        {
            step.Seconds = .08;
        }
        editor.Controller.SetControl(definition.Control, definition);
        var test = editor.TestPlayer.Controller;
        test.Restart();
        var deadline = DateTime.UtcNow.AddSeconds(3);
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) =>
        {
            if (test.Player!.State is ControlInternalPathPlaybackState.Completed or ControlInternalPathPlaybackState.Faulted || DateTime.UtcNow >= deadline)
            {
                frame.Continue = false;
            }
        };
        timer.Start();
        try
        {
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }
        check(test.Player!.State == ControlInternalPathPlaybackState.Completed && test.Player.LastError is null, "Live WPF animation clocks complete the sequence without manual time stepping");
        check(test.Player.Log.Count(entry => !entry.IsKeyframe && entry.Context.Kind == ControlInternalPathEventKind.SequenceCompleted) == 1, "Live clock completion reports one sequence-completed event");
        test.Stop();
    }
}
