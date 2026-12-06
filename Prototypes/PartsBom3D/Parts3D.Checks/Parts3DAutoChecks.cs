using System.IO;
using System.Windows.Media.Media3D;
using CatoriInterfaces.Parts;
using ModelDesignerSharpDX.Controllers;
using ModelDesignerSharpDX.Controls;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Parts;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace BuildingDesigner.Checks;
public static class Parts3DAutoChecks
{
    public static void Run(Action<bool, string> check)
    {
        var catalog = Part3DDocuments.Read(File.ReadAllText("Parts3DAcceptance/program.json"));
        catalog.Assignments.Clear();
        catalog.Stock.Clear();
        var output = catalog.Recipes.Single(item => item.Name == "FinishedAssembly");
        var raw = catalog.Recipes.Single(item => item.Name == "RenamedBlock");
        var material = catalog.Recipes.Single(item => item.Name == "Coating");
        using var world = new ModelWorldSharpDXUC();
        var owner = new WorldWidgetPlacementController(world).Add(new WorldModelInstance { Name = "Generic processing control", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false }, 12);
        var entrance = new ControlInternalPath { Name = "Entrance", Points = new() { new() { Z = 3 }, new() { X = 2, Z = 3 } } };
        var exit = new ControlInternalPath { Name = "Exit", Points = new() { new() { X = 2, Z = 3 }, new() { X = 4, Z = 3 } } };
        var sequence = new ControlInternalPathSequence();
        sequence.Steps.Add(new ControlInternalPathStep { PathId = entrance.PathId, Seconds = 1 });
        sequence.Steps.Add(new ControlInternalPathStep { Kind = ControlInternalPathStepKind.Pause, Seconds = 1 });
        sequence.Steps.Add(new ControlInternalPathStep { PathId = exit.PathId, Seconds = 1 });
        var definition = new ControlInternalPathDefinition { Control = new WorldModelInstance { Name = owner.Name, ModelPath = owner.ModelPath, SourceYUp = false }, ReferenceScaleX = owner.ScaleX, ReferenceScaleY = owner.ScaleY, ReferenceScaleZ = owner.ScaleZ, Paths = new() { entrance, exit }, Sequences = new() { sequence } };
        ControlInternalPathConnections.Designate(definition, sequence);
        owner.InternalPathDefinitionJson = ControlInternalPathPersistence.Write(definition);
        world.Parts.Load(catalog);
        world.Parts.Configure(new Part3DAssignment { ControlInstanceId = owner.InstanceId, OutputPartKey = output.PartKey, Capacity = 2, SequenceId = sequence.SequenceId, ProcessOnSequenceCompleted = true });
        var waiting = world.Parts.Spawn(raw.PartKey, new Point3D());
        world.Parts.LoadPart(waiting.InstanceId, owner.InstanceId, new Point3D(0, 0, 3));
        world.Parts.AddMaterial(owner.InstanceId, material.PartKey, 1);
        var traveler = world.Parts.Spawn(raw.PartKey, new Point3D());
        Guid originalLot = traveler.PartInstanceKey;
        var frame = ControlInternalPathCoordinates.Frame(world.Models.GetControl(owner.InstanceId), definition);
        var external = new WorldPathDefinition { TargetInstanceId = traveler.InstanceId, Seconds = 8 };
        foreach (double x in new[] { -2d, 0d, 4d, 6d })
        {
            var point = frame.Transform(new Point3D(x, 0, 3));
            external.Points.Add(new WorldPathPoint { X = point.X, Y = point.Y, Z = point.Z });
        }
        world.Paths.Load(ControlInternalPathInsertion.Prepare(world.Models, new[] { external }, external.PathId, owner.InstanceId, definition, sequence.SequenceId));
        var before = world.Paths.Items[0];
        var after = world.Paths.Items[1];
        File.WriteAllText("Parts3DAcceptance/initial-scene.json", WorldSceneState.Capture(world));
        File.WriteAllText("Parts3DAcceptance/initial-paths.json", world.SavePathsAndActionZones());
        world.Playback.Play(before);
        world.Playback.Pause();
        world.Playback.AdvanceTime(before.Seconds + 3 + after.Seconds);
        var result = world.Models.GetControl(traveler.InstanceId);
        check(result.Definition.PartKey == output.PartKey && result.Definition.PartInstanceKey != originalLot && !waiting.IsVisible, "Internal sequence completion consumes the BOM and transforms the traveling instance into a newly traced output");
        check((result.Transform.Transform(result.Pivot) - external.Points[^1].Position).Length < .00001 && world.Playback.Current!.Progress == 1, "The produced 3D assembly resumes the external path with the same traveler identity");
        check(world.Parts.Log.Count(line => line.StartsWith("Produced ")) == 1 && world.Parts.Program.Stock.Single().Quantity == .45m, "Automatic processing executes once and consumes material once per completed sequence");
        world.Playback.Stop();
        var nextWaiting = world.Parts.Spawn(raw.PartKey, new Point3D());
        world.Parts.LoadPart(nextWaiting.InstanceId, owner.InstanceId, new Point3D());
        var nextTraveler = world.Parts.Spawn(raw.PartKey, new Point3D());
        external.PathId = Guid.NewGuid();
        external.TargetInstanceId = nextTraveler.InstanceId;
        world.Paths.Load(ControlInternalPathInsertion.Prepare(world.Models, new[] { external }, external.PathId, owner.InstanceId, definition, sequence.SequenceId));
        before = world.Paths.Items[0];
        after = world.Paths.Items[1];
        world.Playback.Play(before);
        world.Playback.Pause();
        world.Playback.AdvanceTime(before.Seconds + 3 + after.Seconds);
        check(nextTraveler.PartKey == raw.PartKey && nextWaiting.IsVisible && world.Playback.Current!.IsPaused && world.Parts.Log.Any(line => line.StartsWith("Waiting for ")), "Missing material holds only the affected traveler without consuming its input parts");
        world.Parts.AddMaterial(owner.InstanceId, material.PartKey, 1);
        var resumed = world.Parts.Process(owner.InstanceId);
        world.Playback.Pause();
        world.Playback.AdvanceTime(after.Seconds);
        var resumedControl = world.Models.GetControl(resumed.InstanceId);
        check(resumed.InstanceId == nextTraveler.InstanceId && resumed.PartKey == output.PartKey && (resumedControl.Transform.Transform(resumedControl.Pivot) - external.Points[^1].Position).Length < .00001, "Supplying missing material completes the held BOM and resumes the replaced output asset on its existing clock");
        world.Playback.Stop();
        string saved = WorldSceneState.Capture(world);
        File.WriteAllText("Parts3DAcceptance/automatic-scene.json", saved);
        File.WriteAllText("Parts3DAcceptance/automatic-paths.json", world.SavePathsAndActionZones());
    }
}
