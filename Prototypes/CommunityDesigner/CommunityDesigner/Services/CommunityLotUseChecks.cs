using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using CommunityDesigner.Models;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Models;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Services;
public static class CommunityLotUseChecks
{
    public static void Run(CommunityDesignerWindow view, List<string> results)
    {
        var generated = CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Mixed lots", 2, 2, 2));
        Check(generated.Lots.Count(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Industrial) == 2, "Requested industrial lot count is preserved", results);
        Check(generated.Lots.Any(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Residential), "Remaining valid street frontage becomes residential lots", results);
        var residentialOnly = CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Residential only", 1, 0, 0));
        Check(residentialOnly.Lots.Count > 0 && residentialOnly.Lots.All(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Residential), "Zero industrial allocation still creates residential lots", results);
        string legacy = "lot:" + Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"Width\":50,\"Depth\":100,\"Color\":\"#B39B72\"}"));
        Check(IndustrialLotDocument.Read(legacy).LotType == LotType.Industrial, "Saved lots without a type retain industrial compatibility", results);
        view.Controller.Files.Restore(generated.ToDocument());
        var library = CommunityBuildingLibrary.Read();
        var house = library.Buildings.First(choice => CommunityHouseFurniture.IsHouse(choice.Definition!));
        var factory = library.Buildings.First(choice => CommunityLotUse.Matches(LotType.Industrial, choice.Definition!));
        var industrial = generated.Lots.First(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Industrial);
        var residential = generated.Lots.First(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Residential);
        var source = CommunitySceneSnapshots.Capture(view);
        var targets = new[] { industrial.InstanceId, residential.InstanceId };
        var houses = CommunityBuildingGenerator.Generate(source, new CommunityBuildingRequest(house.Type, house, false), library.Buildings, Array.Empty<CommunityFurnitureAsset>(), targets);
        Check(houses.Buildings == 1 && houses.Models.Single().ParentInstanceId == residential.InstanceId && houses.Skipped.Count == 1, "Selected houses populate residential lots and skip industrial lots", results);
        var factories = CommunityBuildingGenerator.Generate(source, new CommunityBuildingRequest(factory.Type, factory, false), library.Buildings, Array.Empty<CommunityFurnitureAsset>(), targets);
        Check(factories.Buildings == 1 && factories.Models.Single().ParentInstanceId == industrial.InstanceId, "Selected industrial buildings skip residential lots", results);
        var random = CommunityBuildingGenerator.Generate(source, new CommunityBuildingRequest(CommunityBuildingLibrary.RandomType, null, false), library.Buildings, Array.Empty<CommunityFurnitureAsset>(), targets);
        Check(random.Buildings == 2 && random.Models.All(building => CommunityLotUse.Matches(IndustrialLotDocument.Read(generated.Lots.Single(lot => lot.InstanceId == building.ParentInstanceId).ModelPath).LotType, BuildingDocument.Read(building.ModelPath))), "Totally random building choices respect each lot's type", results);
        var mismatched = CommunityBuildingGenerator.Generate(source, new CommunityBuildingRequest(house.Type, house, false), library.Buildings, Array.Empty<CommunityFurnitureAsset>(), new[] { industrial.InstanceId });
        Check(mismatched.Buildings == 0 && mismatched.Skipped.Single().Contains("Industrial"), "A selected industrial lot rejects a residential building with an explanatory skip", results);
        string document = SceneWorldDocument.Write(source.Document, SceneWorldDocument.ReadModels(source.Document).Concat(random.Models), WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(source.Document)));
        view.Controller.Files.Restore(document);
        string saved = view.Controller.Files.Capture();
        view.Controller.Files.Restore(saved);
        Check(view.CommunitySurface.Models.Items.Count(model => IndustrialLotDocument.IsLot(model.ModelPath) && IndustrialLotDocument.Read(model.ModelPath).LotType == LotType.Industrial) == 2, "Mixed lot types survive save and reopen", results);
        Check(random.Models.All(building => view.CommunitySurface.Models.Items.Any(model => model.InstanceId == building.InstanceId && model.ParentInstanceId == building.ParentInstanceId)), "Lot-aware building identities and attachments survive persistence", results);
        view.Controller.Files.Restore(generated.ToDocument());
        view.CommunitySurface.Models.Select(view.CommunitySurface.Models.Items.Single(model => model.InstanceId == industrial.InstanceId));
        var bindingFrame = new System.Windows.Threading.DispatcherFrame();
        view.Dispatcher.BeginInvoke(() => bindingFrame.Continue = false, System.Windows.Threading.DispatcherPriority.ContextIdle);
        System.Windows.Threading.Dispatcher.PushFrame(bindingFrame);
        view.LotTypeSelector.GetBindingExpression(Selector.SelectedItemProperty)!.UpdateTarget();
        view.LotTypeSelector.SetCurrentValue(Selector.SelectedItemProperty, LotType.Residential);
        view.LotTypeSelector.GetBindingExpression(Selector.SelectedItemProperty)!.UpdateSource();
        bool appliedType = view.Controller.LotEditing.Apply();
        Check(appliedType && IndustrialLotDocument.Read(view.CommunitySurface.Models.Items.Single(model => model.InstanceId == industrial.InstanceId).ModelPath).LotType == LotType.Residential, "Existing lot type can be explicitly changed through the lot editor", results);
        Backfill(view, library, house, results);
        Icons(view, results);
    }
    private static void Backfill(CommunityDesignerWindow view, CommunityBuildingLibrary library, CommunityBuildingChoice house, List<string> results)
    {
        var plan = CommunityLayoutGenerator.Generate(new CommunityGenerationOptions("Legacy industrial layout", 1, 0, 1));
        var models = plan.Models.Where(model => !IndustrialLotDocument.IsLot(model.ModelPath) || IndustrialLotDocument.Read(model.ModelPath).LotType == LotType.Industrial).ToList();
        view.Controller.Files.Restore(SceneWorldDocument.Write(plan.ToDocument(), models, plan.Paths));
        var source = CommunitySceneSnapshots.Capture(view);
        var industrial = models.Single(model => IndustrialLotDocument.IsLot(model.ModelPath));
        string originalLot = industrial.ModelPath;
        var additions = CommunityResidentialLots.Generate(source);
        Check(additions.Count > 0 && additions.All(lot => IndustrialLotDocument.Read(lot.ModelPath).LotType == LotType.Residential), "Existing industrial-only communities gain residential lots on unused frontage", results);
        Check(source.Document == view.Controller.Files.Capture(), "Residential backfill planning leaves the original saved scene untouched", results);
        Check(view.Controller.Buildings.Populate(new CommunityBuildingRequest(house.Type, house, false), library), "Auto populate houses backfills residential lots and places compatible houses", results);
        var world = view.CommunitySurface;
        Check(world.Models.Items.Single(model => model.InstanceId == industrial.InstanceId).ModelPath == originalLot && !world.Models.Items.Any(model => model.ParentInstanceId == industrial.InstanceId), "Existing industrial allocation is unchanged by automatic house population", results);
        var houses = world.Models.Items.Where(model => BuildingDocument.IsBuilding(model.ModelPath)).ToArray();
        Check(houses.Length > 0 && houses.All(building => IndustrialLotDocument.Read(world.Models.Items.Single(lot => lot.InstanceId == building.ParentInstanceId).ModelPath).LotType == LotType.Residential), "Every automatically added house belongs to a residential lot", results);
        Check(CommunityResidentialLots.Generate(CommunitySceneSnapshots.Capture(view)).Count == 0, "Repeated backfill adds no duplicate residential lots", results);
        int count = world.Models.Items.Count;
        Check(!view.Controller.Buildings.Populate(new CommunityBuildingRequest(house.Type, house, false), library) && world.Models.Items.Count == count, "Repeated house population preserves houses, lots and industrial allocation", results);
    }
    private static void Icons(CommunityDesignerWindow view, List<string> results)
    {

        var hashes = new HashSet<string>();
        foreach (string name in new[] { "CreateCommunityButton", "OpenCommunityButton", "SaveCommunityButton", "SaveCommunityAsButton", "FrameCommunityButton", "AddCommunityBuildingButton", "PopulateCommunityLotsButton", "FurnishCommunityHousesButton", "StreetSpacingButton", "AddStreetPathsButton", "AddOutsideStreetsButton", "AddEdgeStreetButton" })
        {
            var button = (Button)view.FindName(name);
            var bitmap = (BitmapSource)((Image)button.Content).Source;
            int stride = (bitmap.PixelWidth * bitmap.Format.BitsPerPixel + 7) / 8;
            var pixels = new byte[stride * bitmap.PixelHeight];
            bitmap.CopyPixels(pixels, stride, 0);
            hashes.Add(Convert.ToHexString(SHA256.HashData(pixels)));
            Check(bitmap.PixelWidth == 128 && bitmap.PixelHeight == 128 && !string.IsNullOrWhiteSpace(button.ToolTip as string), "Distinct PNG resource and descriptive tooltip: " + name, results);
        }
        Check(hashes.Count == 12, "All twelve toolbar actions use different image resources and different artwork", results);
    }
    private static void Check(bool condition, string description, List<string> results)
    {
        if (!condition)
        {
            throw new InvalidOperationException("FAIL: " + description);
        }
        results.Add("PASS: " + description);
        System.IO.File.WriteAllLines("community-designer-checks.log", results);
    }
}
