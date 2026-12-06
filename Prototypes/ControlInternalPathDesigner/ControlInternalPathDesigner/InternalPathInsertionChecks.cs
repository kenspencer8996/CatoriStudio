using System.IO;
using System.Windows.Media.Media3D;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace ControlInternalPathDesigner;
public static class InternalPathInsertionChecks
{
    public static void Run(ControlInternalPathEditorUC editor, Action<bool, string> check)
    {
        var definition = editor.Controller.Capture();
        definition.Sequences[0].Steps[1].Seconds = 5;
        var sequence = definition.Sequences[0];
        ControlInternalPathConnections.Designate(definition, sequence);
        using var scene = new ModelWorldSharpDXUC();
        var owner = new WorldModelInstance { Name = "Inserted control", ModelPath = definition.Control.ModelPath, SourceYUp = false, ScaleX = definition.Control.ScaleX, ScaleY = definition.Control.ScaleY, ScaleZ = definition.Control.ScaleZ };
        scene.Models.Add(owner);
        var traveler = new WorldWidgetPlacementController(scene).Add(new WorldModelInstance { Name = "External traveler", ModelPath = WorkTable3D.AssetReference, SourceYUp = false }, 1);
        owner.InternalPathDefinitionJson = ControlInternalPathPersistence.Write(definition);
        var frame = ControlInternalPathCoordinates.Frame(scene.Models.GetControl(owner.InstanceId), definition);
        var external = new WorldPathDefinition { Name = "Original route", TargetInstanceId = traveler.InstanceId };
        foreach (double x in new[] { -2d, 0d, 4d, 6d })
        {
            var p = frame.Transform(new Point3D(x, 0, 3));
            external.Points.Add(new WorldPathPoint { X = p.X, Y = p.Y, Z = p.Z });
        }
        external.Seconds = ControlInternalPathInsertion.Length(external);
        foreach (double percent in new[] { 10d, 50d, 90d })
        {
            external.Keyframes.Add(new WorldPathKeyframe { PositionPercent = percent, Action = "ShowObject", TargetInstanceId = traveler.InstanceId });
        }
        var original = WorldPathSerialization.Write(new[] { external });
        var split = ControlInternalPathInsertion.Prepare(scene.Models, new[] { external }, external.PathId, owner.InstanceId, definition, sequence.SequenceId);
        check(split.Count == 2 && split[0].PathId == external.PathId && WorldPathSerialization.Write(new[] { external }) == original, "Insertion prepares an atomic split without changing the original route");
        check((split[0].Points[^1].Position - frame.Transform(new Point3D(0, 0, 3))).Length < .00001 && (split[1].Points[0].Position - frame.Transform(new Point3D(4, 0, 3))).Length < .00001, "External segments connect exactly to designated local entrance and exit");
        check(split[0].Keyframes.Count == 1 && split[1].Keyframes.Count == 1 && split[0].InternalTraversal!.InheritedKeyframes.Count == 1, "Keyframes before, within and after the replaced interval are retained and remapped");
        scene.Paths.Load(split);
        var events = new List<ControlInternalPathLogEntry>();
        scene.Playback.Logged += events.Add;
        scene.Playback.PlayAll(scene.Paths.Items);
        var execution = scene.Playback.ExecutionId;
        scene.Playback.Pause();
        scene.Playback.AdvanceTime(split[0].Seconds);
        scene.Playback.AdvanceTime(4.5);
        check(scene.Models.GetControl(traveler.InstanceId).Actions.VisibilityOverride == true, "Inherited traveler keyframe state survives movement-to-pause boundaries");
        check(events.Any(entry => entry.Context.Kind == ControlInternalPathEventKind.PauseStarted) && events.Count(entry => entry.IsKeyframe && entry.Message.Contains("ShowObject")) == 2, "External arrival starts internal processing and preserves the inherited keyframe");
        check(scene.Playback.ExecutionId == execution && scene.Playback.Current!.IsPaused, "Connected phases preserve one playback identity and pause state");
        scene.Playback.AdvanceTime(4.5 + split[1].Seconds);
        var target = scene.Models.GetControl(traveler.InstanceId);
        check((target.Transform.Transform(target.Pivot) - frame.Transform(new Point3D(6, 0, 3))).Length < .00001, "External travel resumes at exit and reaches the original route endpoint");
        check(events.Count(entry => !entry.IsKeyframe && entry.Context.Kind == ControlInternalPathEventKind.SequenceCompleted) == 1 && scene.Playback.Current!.Progress == 1, "Internal completion is reported once before the continuation completes");
        scene.Playback.Stop();
        check(scene.Models.GetControl(traveler.InstanceId).Actions.VisibilityOverride is null, "Stopping the connected program resets retained traveler actions");
        owner.X += 7;
        owner.RotationZ = 30;
        var movedFrame = ControlInternalPathCoordinates.Frame(scene.Models.GetControl(owner.InstanceId), definition);
        check((scene.Paths.Items[0].Points[^1].Position - movedFrame.Transform(new Point3D(0, 0, 3))).Length < .00001 && (scene.Paths.Items[1].Points[0].Position - movedFrame.Transform(new Point3D(4, 0, 3))).Length < .00001, "External connection endpoints follow control movement and rotation");
        string saved = scene.SavePathsAndActionZones();
        check(ControlInternalPathSceneDocument.Read(saved)[owner.InstanceId] == owner.InternalPathDefinitionJson && WorldPathSerialization.Read(saved)[0].InternalTraversal!.SequenceId == sequence.SequenceId, "Studio scene envelope persists control definitions and connected route metadata");
        var cyclic = WorldPathSerialization.Read(saved);
        cyclic[1].InternalTraversal = new ControlInternalPathTraversal { ControlInstanceId = owner.InstanceId, SequenceId = sequence.SequenceId, DefinitionJson = owner.InternalPathDefinitionJson, ResumePathId = cyclic[0].PathId };
        bool rejected = false;
        try
        {
            WorldPathProgram.Validate(scene.Models, cyclic);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected, "Cyclic or disconnected continuation programs are rejected before playback");
        var missing = WorldPathSerialization.Read(saved);
        missing.RemoveAt(1);
        rejected = false;
        try
        {
            WorldPathProgram.Validate(scene.Models, missing);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }
        check(rejected, "Deleting a required continuation produces a preflight error");
        var persistence = ControlInternalPathPersistence.Read(ControlInternalPathPersistence.Write(definition));
        check(persistence.Sequences[0].Entrance!.ConnectionId == sequence.Entrance!.ConnectionId && persistence.Sequences[0].Exit!.ConnectionId == sequence.Exit!.ConnectionId, "Reusable entrance and exit identities survive JSON reopen");
        File.WriteAllText("internal-insertion-definition.json", ControlInternalPathPersistence.Write(definition));
        File.WriteAllText("internal-insertion-paths.json", saved);
        File.WriteAllText("internal-insertion-models.json", System.Text.Json.JsonSerializer.Serialize(scene.Models.Items));
    }
}
