using System.IO;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using ModelDesignerSharpDX.Services;
namespace Parts3D.Checks;
public static class Parts3DRuntimeFixtureGenerator
{
    public static void Generate(Action<bool, string> check)
    {
        string scene = File.ReadAllText("Parts3DAcceptance/initial-scene.json");
        var models = SceneWorldDocument.ReadModels(scene);
        var view = new ViewEntity { ViewId = 1, WorldType = ViewWorldType.ThreeDimensional, WorldPathsJson = File.ReadAllText("Parts3DAcceptance/initial-paths.json") };
        view.WorldModels = models.Select(model => new ViewWorldModelEntity { ViewId = 1, InstanceId = model.InstanceId, Name = model.Name, ModelPath = model.ModelPath, SourceYUp = model.SourceYUp, X = model.X, Y = model.Y, Z = model.Z, ScaleX = model.ScaleX, ScaleY = model.ScaleY, ScaleZ = model.ScaleZ, RotationX = model.RotationX, RotationY = model.RotationY, RotationZ = model.RotationZ, IsVisible = model.IsVisible }).ToList();
        var roomScene = new ViewSceneEntity { Scene3DJson = scene, UserControlXamlPath = Path.GetFullPath("RoomDesignerSharpDX/Views/StudioRoomSharpDXUC.xaml") };
        string initializers = File.ReadAllText("internal-default-generated.txt") + ModelWorldGeneration.Initializers(view) + ScenePart3DGeneration.Initializers(roomScene, "_view.Room3D", true);
        check(initializers.Contains("Part3DProgram") && initializers.Contains("PartRootInstanceId") && !initializers.Contains("Part3DDocuments.Read"), "Studio emits explicit physical part definitions, occurrences and runtime assignments");
        string folder = Path.Combine(Environment.CurrentDirectory, "Parts3DRuntimeAcceptance", "Game");
        BuildingDesigner.Checks.InternalPathRuntimeFixtureGenerator.Generate(folder, initializers);
        string projectPath = Path.Combine(folder, "InternalPathRuntime.csproj");
        var project = System.Xml.Linq.XDocument.Load(projectPath);
        project.Root!.Add(new System.Xml.Linq.XElement("ItemGroup", new System.Xml.Linq.XElement("ProjectReference", new System.Xml.Linq.XAttribute("Include", "../CatoriUCLibrary/CatoriUCLibrary.csproj"))));
        project.Save(projectPath);
        File.WriteAllText(Path.Combine(folder, "RuntimeWindow.xaml"), """
            <Window x:Class="InternalPathRuntime.RuntimeWindow" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:world="clr-namespace:ModelDesignerSharpDX.Views;assembly=ModelDesignerSharpDX" xmlns:room="clr-namespace:RoomDesignerSharpDX.Views;assembly=RoomDesignerSharpDX" Title="Generated 3D parts and room acceptance" Width="1000" Height="650" Loaded="Runtime_Loaded">
              <Grid>
                <world:ModelWorldSharpDXUC x:Name="World3D" />
                <room:StudioRoomSharpDXUC x:Name="Room3D" Visibility="Hidden" IsEditing="False" SceneDefinitionJson="{}{{SCENE}}" />
              </Grid>
            </Window>
            """.Replace("{{SCENE}}", System.Security.SecurityElement.Escape(ModelDesignerSharpDX.Parts.Part3DSceneDocument.WithoutProgram(scene)), StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(folder, "RuntimeController.cs"), """
            using System.IO;
            using System.Windows;
            using ModelDesignerSharpDX.InternalPaths;
            using ModelDesignerSharpDX.Controls;
            using ModelDesignerSharpDX.Models;
            namespace InternalPathRuntime;
            public sealed class RuntimeController
            {
                private readonly RuntimeWindow _view;
                public RuntimeController(RuntimeWindow view)
                {
                    _view = view;
            {{INITIALIZERS}}
                }
                public void Check()
                {
                    var results = new List<string>();
                    void Require(bool condition, string message)
                    {
                        if (!condition)
                        {
                            throw new InvalidOperationException(message);
                        }
                        results.Add("PASS: " + message);
                    }
                    try
                    {
                        Require(ModelDesignerSharpDX.Parts.Part3DSceneDocument.Read("").Recipes.Count == 0 && ModelDesignerSharpDX.Parts.Part3DSceneDocument.ReadInstances(" \r\n\t").Count == 0, "The exported runtime accepts absent optional parts scene data");
                        var world = _view.World3D;
                        var root = world.Paths.Items.Single(path => path.InternalTraversal is not null);
                        var after = world.Paths.Items.Single(path => path.PathId == root.InternalTraversal!.ResumePathId);
                        var output = world.Parts.Program.Recipes.Single(recipe => recipe.Name == "FinishedAssembly");
                        var raw = world.Parts.Program.Recipes.Single(recipe => recipe.Name == "RenamedBlock");
                        var material = world.Parts.Program.Recipes.Single(recipe => recipe.IsMeasured);
                        var traveler = world.Models.Items.Single(model => model.InstanceId == root.TargetInstanceId);
                        Guid originalTrace = traveler.PartInstanceKey;
                        world.Playback.Play(root);
                        world.Playback.Pause();
                        world.Playback.AdvanceTime(root.Seconds + 3 + after.Seconds);
                        var finished = world.Models.GetControl(root.TargetInstanceId);
                        Require(finished.Definition.PartKey == output.PartKey && finished.Definition.PartInstanceKey != originalTrace, "Generated runtime consumes physical inputs and produces an independently traced 3D assembly");
                        Require((finished.Transform.Transform(finished.Pivot) - after.Points[^1].Position).Length < .00001, "Generated assembly resumes its external path through the existing animation clock");
                        Require(world.Parts.Program.Stock.Single().Quantity == .45m && world.Parts.Log.Count(line => line.StartsWith("Produced ")) == 1, "Generated processing consumes measured material and scrap exactly once");
                        Require(world.Models.Items.Count(model => model.PartRootInstanceId == traveler.InstanceId && model.InstanceId != traveler.InstanceId) == 2, "Generated finished assembly retains both authored child occurrences");
                        world.Playback.Stop();
                        var ownerId = root.InternalTraversal!.ControlInstanceId;
                        var next = world.Parts.Spawn(raw.PartKey, new());
                        world.Parts.LoadPart(next.InstanceId, ownerId, new());
                        var nextTraveler = world.Parts.Spawn(raw.PartKey, new());
                        root.TargetInstanceId = nextTraveler.InstanceId;
                        after.TargetInstanceId = nextTraveler.InstanceId;
                        world.Playback.Play(root);
                        world.Playback.Pause();
                        world.Playback.AdvanceTime(root.Seconds + 3 + after.Seconds);
                        Require(world.Playback.Current!.IsPaused && next.IsVisible && nextTraveler.PartKey == raw.PartKey, "Generated runtime holds a traveler safely when required material is missing");
                        world.Parts.AddMaterial(ownerId, material.PartKey, 1);
                        world.Parts.Process(ownerId);
                        world.Playback.Pause();
                        world.Playback.AdvanceTime(after.Seconds);
                        Require(world.Models.GetControl(nextTraveler.InstanceId).Definition.PartKey == output.PartKey && world.Playback.Current!.Progress == 1, "Generated held processing resumes after material replenishment");
                        world.Playback.Stop();
                        var first = new WorldModelInstance { Name = "FreshHostOne", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false };
                        var second = new WorldModelInstance { Name = "FreshHostTwo", ModelPath = PaintMachine3D.AssetReference, SourceYUp = false };
                        world.Models.Add(first);
                        world.Models.Add(second);
                        var definition = ControlInternalPathPersistence.Read(first.InternalPathDefinitionJson);
                        Require(definition.Paths.Count == 2 && definition.Sequences[0].Steps[1].Seconds == 8 && definition.Paths[0].Keyframes.Count == 1, "Generated asset defaults include multiple paths, pause durations and host keyframes");
                        first.InternalPathDefinitionJson = "";
                        Require(!string.IsNullOrEmpty(second.InternalPathDefinitionJson), "Generated instances keep independent copies of their asset default");
                        ControlInternalPathDefaults.Restore(first);
                        Require(!string.IsNullOrEmpty(first.InternalPathDefinitionJson), "Generated instances support restoring the baked asset default");
                        var roomWorld = _view.Room3D.WorldEditor;
                        Require(roomWorld.Parts.Program.Recipes.Count == world.Parts.Program.Recipes.Count && roomWorld.Parts.Program.Assignments.Count == 1, "Generated room retains its explicitly compiled BOM program after scene loading");
                        var roomRoot = roomWorld.Paths.Items.Single(path => path.InternalTraversal is not null);
                        var roomAfter = roomWorld.Paths.Items.Single(path => path.PathId == roomRoot.InternalTraversal!.ResumePathId);
                        roomWorld.Playback.Play(roomRoot);
                        roomWorld.Playback.Pause();
                        roomWorld.Playback.AdvanceTime(roomRoot.Seconds + 3 + roomAfter.Seconds);
                        Require(roomWorld.Models.GetControl(roomRoot.TargetInstanceId).Definition.PartKey == output.PartKey && roomWorld.Playback.Current!.Progress == 1, "Generated room processes the same physical BOM and continues its traveler");
                        roomWorld.Dispose();
                        world.Dispose();
                        File.WriteAllLines("parts3d-generated-runtime-checks.log", results);
                        Application.Current.Shutdown(0);
                    }
                    catch (Exception error)
                    {
                        results.Add(error.ToString());
                        File.WriteAllLines("parts3d-generated-runtime-checks.log", results);
                        Application.Current.Shutdown(1);
                    }
                }
            }
            """.Replace("{{INITIALIZERS}}", initializers, StringComparison.Ordinal));
        RuntimeFixtureSources.CopyDependencies(Path.GetDirectoryName(folder)!);
        ModelSceneRuntimeExporter.Ensure(folder, new[] { roomScene }, true);
        check(File.Exists(Path.Combine(folder, "SharpDXRuntime", "ModelDesignerSharpDX", "Parts", "Part3DWorld.cs")), "The source exporter packages generic 3D part processing for a fresh runtime");
    }
}
