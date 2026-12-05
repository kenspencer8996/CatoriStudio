using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
namespace ControlInternalPathDesigner;
public static class InternalPathEventChecks
{
    public static void Run(ControlInternalPathEditorUC editor, Action<bool, string> check)
    {
        var definition = editor.Controller.Capture();
        var sequence = definition.Sequences.Single();
        sequence.Events.Add(new ControlInternalPathEventBinding { Kind = ControlInternalPathEventKind.SequenceStarted, ActionJson = "ShowObject" });
        sequence.Steps[1].Events.Add(new ControlInternalPathEventBinding { Kind = ControlInternalPathEventKind.PauseStarted, ActionJson = "StartPainting" });
        sequence.Steps[1].Events.Add(new ControlInternalPathEventBinding { Kind = ControlInternalPathEventKind.PauseCompleted, ActionJson = "StopPainting" });
        sequence.Steps[1].Keyframes.Add(new WorldPathKeyframe { PositionPercent = 50, Action = "StopPainting" });
        var world = editor.PreviewWorld;
        var owner = editor.Controller.Owner!;
        var traveler = new WorldWidgetPlacementController(world).Add(new WorldModelInstance { Name = "Event test traveler", ModelPath = WorkTable3D.AssetReference, SourceYUp = false }, 1);
        using (var player = new ControlInternalPathSequencePlayer(world.Models, world, owner.InstanceId, traveler.InstanceId, definition, sequence.SequenceId))
        {
            var events = new List<ControlInternalPathEvent>();
            player.EventReported += events.Add;
            player.Play();
            player.Pause();
            player.AdvanceTime(2);
            check(player.State == ControlInternalPathPlaybackState.Paused && player.CurrentStep!.Kind == ControlInternalPathStepKind.Pause && Math.Abs(player.ElapsedSeconds - 2) < .0001, "Sequence transitions to the inherited pause using the existing path clock");
            check(world.Models.GetControl(owner.InstanceId).PaintMachine!.IsPainting, "Pause-start event executes the control action through its interface");
            player.AdvanceTime(2.5);
            check(!world.Models.GetControl(owner.InstanceId).PaintMachine!.IsPainting && player.Log.Count(entry => entry.IsKeyframe && entry.Context.ElapsedSeconds == 4.5) == 1, "Pause keyframe crosses once at its configured time and logs exact elapsed time");
            player.AdvanceTime(4.5);
            var expected = new[] { ControlInternalPathEventKind.SequenceStarted, ControlInternalPathEventKind.StepEntered, ControlInternalPathEventKind.StepExited, ControlInternalPathEventKind.StepEntered, ControlInternalPathEventKind.PauseStarted, ControlInternalPathEventKind.PauseCompleted, ControlInternalPathEventKind.StepExited, ControlInternalPathEventKind.StepEntered, ControlInternalPathEventKind.StepExited, ControlInternalPathEventKind.SequenceCompleted };
            check(events.Select(item => item.Kind).SequenceEqual(expected), "Sequence, step and pause events are ordered and reported exactly once");
            check(events.All(item => item.ControlInstanceId == owner.InstanceId && item.TravelerInstanceId == traveler.InstanceId && item.SequenceId == sequence.SequenceId && item.ExecutionId == player.ExecutionId), "Every event identifies execution, control instance, sequence and traveler");
            check(events.Where(item => item.Kind is not (ControlInternalPathEventKind.SequenceStarted or ControlInternalPathEventKind.SequenceCompleted)).All(item => sequence.Steps.Any(step => step.StepId == item.StepId)), "Step and pause events identify the authored step");
            check(player.State == ControlInternalPathPlaybackState.Completed && player.ElapsedSeconds == 9 && player.RemainingSeconds == 0 && player.LastError is null, "Full test sequence completes with exact elapsed and remaining time");
            var previous = player.ExecutionId;
            player.Restart();
            player.Pause();
            check(player.ExecutionId != previous && player.ElapsedSeconds == 0, "Restart creates a fresh independent execution and resets keyframe crossings");
        }
        var unsupported = ControlInternalPathDocument.Clone(definition);
        unsupported.Sequences[0].Steps[0].Keyframes.Add(new WorldPathKeyframe { Action = "UnsupportedControlAction", PositionPercent = 20 });
        bool rejected = false;
        try
        {
            using var invalid = new ControlInternalPathSequencePlayer(world.Models, world, owner.InstanceId, traveler.InstanceId, unsupported, sequence.SequenceId);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected, "Unsupported actions are rejected through GetActions before execution");
        var wrongScope = ControlInternalPathDocument.Clone(definition);
        wrongScope.Sequences[0].Events.Add(new ControlInternalPathEventBinding { Kind = ControlInternalPathEventKind.PauseStarted, ActionJson = "ShowObject" });
        rejected = false;
        try
        {
            ControlInternalPathCompiler.Compile(wrongScope, sequence.SequenceId, owner.InstanceId, traveler.InstanceId);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected, "Inapplicable event scopes are rejected before playback");
        editor.Controller.SetControl(definition.Control, definition);
    }
}
