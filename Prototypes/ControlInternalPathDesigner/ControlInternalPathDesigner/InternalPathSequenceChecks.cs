using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace ControlInternalPathDesigner;
public static class InternalPathSequenceChecks
{
    public static void Run(ControlInternalPathEditorUC editor, Action<bool, string> check)
    {
        var definition = ControlInternalPathEditorController.Clone(editor.Controller.Capture());
        definition.Paths.Clear();
        definition.Sequences.Clear();
        var entrance = new ControlInternalPath { Name = "Entrance", Points = new() { new() { X = 0, Z = 3 }, new() { X = 2, Z = 3 } } };
        var exit = new ControlInternalPath { Name = "Exit", Points = new() { new() { X = 2, Z = 3 }, new() { X = 4, Z = 3 } } };
        definition.Paths.AddRange(new[] { entrance, exit });
        var sequence = new ControlInternalPathSequence { Name = "Entrance, process, exit" };
        sequence.Steps.Add(new ControlInternalPathStep { Name = "Entrance", Kind = ControlInternalPathStepKind.Movement, PathId = entrance.PathId, Seconds = 2 });
        sequence.Steps.Add(new ControlInternalPathStep { Name = "Processing", Kind = ControlInternalPathStepKind.Pause, Seconds = 5 });
        sequence.Steps.Add(new ControlInternalPathStep { Name = "Exit", Kind = ControlInternalPathStepKind.Movement, PathId = exit.PathId, Seconds = 2 });
        definition.Sequences.Add(sequence);
        editor.Controller.SetControl(definition.Control, definition);
        var world = editor.PreviewWorld;
        var owner = editor.Controller.Owner!;
        var traveler = new WorldWidgetPlacementController(world).Add(new WorldModelInstance { Name = "Sequence acceptance object", ModelPath = WorkTable3D.AssetReference, SourceYUp = false }, 1);
        var plan = ControlInternalPathCompiler.Compile(definition, sequence.SequenceId, owner.InstanceId, traveler.InstanceId);
        check(plan.Count == 3 && plan.Sum(step => step.Path.Seconds) == 9 && plan.Select(step => step.StartSeconds).SequenceEqual(new[] { 0d, 2d, 7d }), "Connected movement/pause/movement steps retain 2/5/2 durations and nine-second ordering");
        check(plan[1].Path.IsPause && plan[1].Path.Points.All(point => point.Position == new Point3D(2, 0, 3)), "Pause position is inherited exactly from the preceding movement endpoint");
        using var space = new ControlInternalPathCoordinateSpace(world.Models, owner.InstanceId, definition);
        var target = world.Models.GetControl(traveler.InstanceId);
        using (var pause = new WorldPathPlayer(target, plan[1].Path, null, space))
        {
            pause.Play();
            pause.Pause();
            pause.AdvanceTime(2.5);
            var expected = space.Transform.Transform(new Point3D(2, 0, 3));
            check(Math.Abs(pause.Progress - .5) < .000001 && (target.Transform.Transform(target.Pivot) - expected).Length < .000001, "Existing WorldPathPlayer clock advances pause time without spatial movement");
            owner.X += 5;
            var moved = space.Transform.Transform(new Point3D(2, 0, 3));
            check((target.Transform.Transform(target.Pivot) - moved).Length < .000001 && Math.Abs(pause.Progress - .5) < .000001, "A paused traveler follows live control transforms without changing sequence time");
        }
        using (var movement = new WorldPathPlayer(target, plan[0].Path, null, space))
        {
            movement.Play();
            movement.Pause();
            movement.AdvanceTime(1);
            check(Math.Abs(movement.Progress - .5) < .000001 && (target.Transform.Transform(target.Pivot) - space.Transform.Transform(new Point3D(1, 0, 3))).Length < .000001, "Existing WPF path keyframes interpolate movement in the control-relative frame");
        }
        var ordinary = new WorldPathDefinition { Seconds = 2, Points = new() { new() { X = 100, Y = 100, Z = 3 }, new() { X = 110, Y = 100, Z = 3 } } };
        using (var movement = new WorldPathPlayer(target, ordinary, null))
        {
            movement.Play();
            movement.Pause();
            movement.AdvanceTime(1);
            check((target.Transform.Transform(target.Pivot) - new Point3D(105, 100, 3)).Length < .000001, "Existing world-coordinate path playback remains unchanged");
        }
        var steps = editor.SequenceEditor.Controller;
        steps.AddPause();
        var added = steps.Selected!.Steps.Last();
        check(steps.Selected.Steps.Count == 4, "Sequences are not limited to three steps");
        steps.MoveStep(-1);
        check(steps.Selected.Steps[2].StepId == added.StepId, "Step reorder preserves stable identity");
        steps.DeleteStep();
        check(steps.Selected.Steps.Count == 3, "Selected steps can be deleted without changing remaining identities");
        steps.Validate();
        var disconnected = ControlInternalPathEditorController.Clone(definition);
        disconnected.Paths[1].Points[0].X = 3;
        bool rejected = false;
        try
        {
            ControlInternalPathCompiler.Compile(disconnected, sequence.SequenceId, owner.InstanceId, traveler.InstanceId);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected, "Disconnected movement steps are rejected before playback");
        var invalidPause = ControlInternalPathEditorController.Clone(definition);
        invalidPause.Sequences[0].Steps[0].Kind = ControlInternalPathStepKind.Pause;
        rejected = false;
        try
        {
            ControlInternalPathCompiler.Compile(invalidPause, sequence.SequenceId, owner.InstanceId, traveler.InstanceId);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected, "A pause without an inherited position is rejected");
        steps.AddSequence();
        check(editor.Controller.Capture().Sequences.Count == 2 && steps.Selected!.Steps.Count == 0, "A control can contain independent ordered sequences");
        steps.DeleteSequence();
        world.Models.Remove(traveler.InstanceId);
    }
}
