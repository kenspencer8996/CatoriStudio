using System.IO;
using ModelDesignerSharpDX.InternalPaths;
namespace ControlInternalPathDesigner;
public static class InternalPathPersistenceChecks
{
    public static void Run(ControlInternalPathEditorUC editor, Action<bool, string> check)
    {
        var definition = editor.Controller.Capture();
        string filename = Path.Combine(Path.GetTempPath(), "internal-path-" + Guid.NewGuid() + ".json");
        try
        {
            ControlInternalPathPersistence.Save(filename, definition);
            var reopened = ControlInternalPathPersistence.Open(filename);
            check(reopened.DefinitionId == definition.DefinitionId && reopened.Paths.Select(path => path.PathId).SequenceEqual(definition.Paths.Select(path => path.PathId)), "JSON save/open retains reusable definition and local path identities");
            check(reopened.Sequences[0].Steps[1].Events.Count == 2 && reopened.Sequences[0].Steps[1].Keyframes[0].PositionPercent == 50 && reopened.Sequences[0].Steps.Sum(step => step.Seconds) == 9, "JSON retains ordered steps, durations, event bindings and pause keyframes");
            reopened.Sequences[0].Steps[1].Seconds = 6;
            ControlInternalPathPersistence.Save(filename, reopened);
            check(ControlInternalPathPersistence.Open(filename).Sequences[0].Steps[1].Seconds == 6 && definition.Sequences[0].Steps[1].Seconds == 5, "Reopened definitions can be modified and saved independently");
            var invalid = ControlInternalPathDocument.Clone(definition);
            invalid.Version = 99;
            bool rejected = false;
            try
            {
                ControlInternalPathPersistence.Write(invalid);
            }
            catch (ArgumentException)
            {
                rejected = true;
            }
            check(rejected, "Unsupported persistence versions are rejected without replacing a file");
            var test = editor.TestPlayer.Controller;
            test.Restart();
            test.Pause();
            var firstExecution = test.Player!.ExecutionId;
            test.Player.AdvanceTime(3);
            check(test.Player.State == ControlInternalPathPlaybackState.Paused && test.Player.CurrentStep!.Name == "Processing" && Math.Abs(test.Player.RemainingSeconds - 6) < .001, "Designer test transport displays selected step and exact remaining time");
            var second = new ControlInternalPathEditorUC();
            try
            {
                second.Controller.SetControl(definition.Control, definition);
                second.TestPlayer.Controller.Restart();
                second.TestPlayer.Controller.Pause();
                second.TestPlayer.Controller.Player!.AdvanceTime(1);
                check(second.TestPlayer.Controller.Player.ExecutionId != firstExecution && second.TestPlayer.Controller.Player.ElapsedSeconds == 1 && test.Player.ElapsedSeconds == 3, "Two instances of one definition maintain independent execution state and clocks");
                second.TestPlayer.Controller.Player.AdvanceTime(8);
                check(second.TestPlayer.Controller.Player.State == ControlInternalPathPlaybackState.Completed && test.Player.State == ControlInternalPathPlaybackState.Paused, "Completing one instance cannot advance another instance");
            }
            finally
            {
                second.Dispose();
            }
            test.Restart();
            test.Pause();
            check(test.Player!.ExecutionId != firstExecution && test.Player.ElapsedSeconds == 0, "Designer restart rebuilds execution from the current editable definition");
            test.Stop();
            check(test.Player is null, "Designer stop releases execution and restores sample pose");
            editor.Files.Open(filename);
            check(editor.Controller.Capture().Sequences[0].Steps[1].Seconds == 6, "Designer file controller reopens editable existing definitions");
            check(!Directory.EnumerateFiles(Path.GetDirectoryName(filename)!, Path.GetFileName(filename) + ".*.tmp").Any(), "Atomic JSON saves leave no temporary files");
        }
        finally
        {
            File.Delete(filename);
        }
    }
}
