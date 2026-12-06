using System.IO;
using System.Text.Json;
using Catori.Studio.Dev.Data.Entities;
using Catori.Studio.Dev.UserControls.Objects.CodeGenerators;
using ModelDesignerSharpDX.InternalPaths;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
using ModelDesignerSharpDX.Views;
namespace BuildingDesigner.Checks;
public static class InternalPathStudioChecks
{
    public static void Run(Action<bool, string> check)
    {
        using var world = new ModelWorldSharpDXUC();
        var models = JsonSerializer.Deserialize(File.ReadAllText("internal-insertion-models.json"), ModelJsonContext.Default.ListWorldModelInstance)!;
        world.Models.Load(models);
        world.LoadPaths(File.ReadAllText("internal-insertion-paths.json"));
        var owner = models.Single(model => !string.IsNullOrWhiteSpace(model.InternalPathDefinitionJson));
        var traveler = models.Single(model => model.InstanceId != owner.InstanceId);
        var namedDefinition = ControlInternalPathPersistence.Read(owner.InternalPathDefinitionJson);
        namedDefinition.Paths[0].Name = WorldControlPathNames.Prefix(owner.Name) + "Path1";
        namedDefinition.Paths[0].AutoNameFromControl = true;
        owner.InternalPathDefinitionJson = ControlInternalPathPersistence.Write(namedDefinition);
        foreach (var path in world.Paths.Items)
        {
            if (path.InternalTraversal is { } link)
            {
                link.DefinitionJson = owner.InternalPathDefinitionJson;
            }
            foreach (var connection in new[] { path.StartConnection, path.EndConnection }.OfType<WorldPathControlConnection>())
            {
                connection.DefinitionJson = owner.InternalPathDefinitionJson;
            }
        }
        WorldControlNaming.Rename(world, owner, "RawConveyorL");
        check(ControlInternalPathPersistence.Read(owner.InternalPathDefinitionJson).Paths[0].Name == "RawConveyorLPath1" && ControlInternalPathPersistence.Read(world.Paths.Items[0].InternalTraversal!.DefinitionJson).Paths[0].Name == "RawConveyorLPath1", "Renaming a Studio control updates reusable and connected internal path names without changing execution IDs");
        var originalIds = world.Paths.Items.Select(path => path.PathId).ToArray();
        string saved = WorldSceneState.Capture(world);
        using (var reopened = new ModelWorldSharpDXUC())
        {
            WorldSceneState.Load(reopened, saved);
            check(reopened.Models.Items.Single(model => model.InstanceId == owner.InstanceId).InternalPathDefinitionJson == owner.InternalPathDefinitionJson && reopened.Paths.Items[0].InternalTraversal!.ControlInstanceId == owner.InstanceId, "Studio scene reopen retains associated control definitions and execution connections");
        }
        var clipboard = WorldObjectClipboard.Copy(world, new[] { owner.InstanceId, traveler.InstanceId });
        var copies = WorldObjectClipboard.Paste(world, clipboard);
        var copiedOwner = copies.Single(model => !string.IsNullOrWhiteSpace(model.InternalPathDefinitionJson));
        var copiedTraveler = copies.Single(model => model.InstanceId != copiedOwner.InstanceId);
        var copiedRoot = world.Paths.Items.Single(path => path.TargetInstanceId == copiedTraveler.InstanceId && path.InternalTraversal is not null);
        check(copiedRoot.InternalTraversal!.ControlInstanceId == copiedOwner.InstanceId && world.Paths.Items.Any(path => path.PathId == copiedRoot.InternalTraversal.ResumePathId && path.TargetInstanceId == copiedTraveler.InstanceId), "Studio copy/paste remaps connected controls, travelers and continuation route identities");
        world.Playback.Play(copiedRoot);
        world.Playback.Pause();
        world.Playback.AdvanceTime(copiedRoot.Seconds + 9 + world.Paths.Items.Single(path => path.PathId == copiedRoot.InternalTraversal.ResumePathId).Seconds);
        check(world.Playback.Current!.Progress == 1, "A copied connected route executes independently through its copied control");
        world.Playback.Stop();
        world.Paths.Load(world.Paths.Items.Where(path => originalIds.Contains(path.PathId)).ToArray());
        foreach (var copy in copies)
        {
            world.Models.Remove(copy.InstanceId);
        }
        var designer = new ControlInternalPathDesignerWindow(world, owner, world.Paths.Items[0]);
        try
        {
            designer.Controller.Apply();
            check(!string.IsNullOrWhiteSpace(owner.InternalPathDefinitionJson), "Studio designer window controller applies the reusable definition to the selected instance");
        }
        finally
        {
            designer.Close();
        }
        var view = new ViewEntity { ViewId = 1, WorldType = ViewWorldType.ThreeDimensional, WorldPathsJson = world.SavePathsAndActionZones() };
        view.WorldModels = world.Models.Items.Select(model => new ViewWorldModelEntity { ViewId = 1, InstanceId = model.InstanceId, Name = model.Name, ModelPath = model.ModelPath, SourceYUp = model.SourceYUp, X = model.X, Y = model.Y, Z = model.Z, ScaleX = model.ScaleX, ScaleY = model.ScaleY, ScaleZ = model.ScaleZ, RotationX = model.RotationX, RotationY = model.RotationY, RotationZ = model.RotationZ }).ToList();
        string generated = ModelWorldGeneration.Initializers(view);
        check(generated.Contains("InternalTraversal = new") && generated.Contains("InheritedKeyframes = new()") && generated.Contains("StartConnection = new") && generated.Contains("InternalPathDefinitionJson ="), "Studio generator emits explicit internal programs, anchors and associated reusable definitions");
        check(!generated.Contains("WorldPathsJson") && !generated.Contains("WorldPathSerialization.Read"), "Generated runtime receives explicit objects rather than interpreting Studio layout metadata");
        File.WriteAllText("internal-generated-initializers.txt", generated);
        string folder = Path.Combine(Environment.CurrentDirectory, "InternalPathRuntimeAcceptance", "Game");
        InternalPathRuntimeFixtureGenerator.Generate(folder, generated);
        ModelSceneRuntimeExporter.Ensure(folder, Array.Empty<ViewSceneEntity>(), true);
        string exportedProject = File.ReadAllText(Path.Combine(folder, "SharpDXRuntime", "ModelDesignerSharpDX", "ModelDesignerSharpDX.csproj"));
        check(exportedProject.Contains("..\\..\\..\\CatoriShared") || exportedProject.Contains("../../../CatoriShared"), "Runtime exporter rebinds the shared keyframe runner to the existing generated dependency");
        check(File.Exists(Path.Combine(folder, "SharpDXRuntime", "ModelDesignerSharpDX", "InternalPaths", "ControlInternalPathSequencePlayer.cs")), "Real source exporter includes generic internal playback and connection implementations");
    }
}
