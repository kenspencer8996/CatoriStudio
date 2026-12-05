using System.IO;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using CommunityDesigner.Models;
using CommunityDesigner.Services;
using CommunityDesigner.Views;
using ModelDesignerSharpDX.Services;
namespace CommunityDesigner.Controllers;
public sealed class CommunityBuildingController
{
    private readonly CommunityDesignerWindow view;
    private CommunityBuildingRequest? pending;
    private CommunityBuildingLibrary? library;
    private IReadOnlyList<CommunityFurnitureAsset> furniture = Array.Empty<CommunityFurnitureAsset>();
    public bool IsPlacing => pending is not null;
    public CommunityBuildingController(CommunityDesignerWindow view)
    {
        this.view = view;
    }
    public void Open(bool populate)
    {
        Cancel();
        view.Controller.EdgeStreets.Cancel();
        try
        {
            new CommunityBuildingDialog(view, populate).ShowDialog();
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException)
        {
            view.CommunityStatus.Text = error.Message;
        }
    }
    public bool Configure(CommunityBuildingRequest request, CommunityBuildingLibrary selectedLibrary, bool populate)
    {
        library = selectedLibrary;
        furniture = request.FurnishHouses && selectedLibrary.Buildings.Any(b => b.Definition is not null && CommunityHouseFurniture.IsHouse(b.Definition) && (request.Type == CommunityBuildingLibrary.RandomType || b.Type == request.Type) && (request.Choice is null || b.Path == request.Choice.Path)) ? selectedLibrary.ReadFurniture() : Array.Empty<CommunityFurnitureAsset>();
        var selected = view.CommunitySurface.Models.Selected;
        if (populate || selected is not null && IndustrialLotDocument.IsLot(selected.ModelPath))
        {
            return Populate(request, selectedLibrary, populate ? null : selected!.InstanceId);
        }
        pending = request;
        view.Controller.Input.Cancel();
        view.CommunitySurface.CloseToolPanels();
        view.CommunitySurface.Cursor = Cursors.Cross;
        view.CommunityStatus.Text = "Click a clear position to place the building. Escape cancels.";
        return true;
    }
    public bool Populate(CommunityBuildingRequest request, CommunityBuildingLibrary selectedLibrary, Guid? selectedLot = null)
    {
        var source = CommunitySceneSnapshots.Capture(view);
        if (selectedLot is null)
        {
            var newLots = CommunityResidentialLots.Generate(source);
            if (newLots.Count > 0)
            {
                string document = SceneWorldDocument.Write(source.Document, SceneWorldDocument.ReadModels(source.Document).Concat(newLots), WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(source.Document)));
                view.Controller.Files.Restore(document);
                source = CommunitySceneSnapshots.Capture(view);
            }
        }
        var ids = view.CommunitySurface.Models.Items.Where(m => IndustrialLotDocument.IsLot(m.ModelPath) && (!selectedLot.HasValue || m.InstanceId == selectedLot.Value)).Select(m => m.InstanceId).ToArray();
        if (ids.Length == 0)
        {
            view.CommunityStatus.Text = "Add street lots first, or choose Add building to place one directly on the surface.";
            return false;
        }
        var plan = CommunityBuildingGenerator.Generate(source, request, selectedLibrary.Buildings, furniture, ids);
        return Apply(source, plan);
    }
    public bool PlaceFromClick(MouseButtonEventArgs e)
    {
        if (pending is null || e.ChangedButton != MouseButton.Left || !view.CommunitySurface.Designer.Viewport.IsMouseOver)
        {
            return false;
        }
        e.Handled = true;
        var point = WorldPathDrawing.ProjectToHeight(view.CommunitySurface.Designer.Viewport, e.GetPosition(view.CommunitySurface.Designer.Viewport), 0);
        if (point is not Point3D position)
        {
            return true;
        }
        try
        {
            var source = CommunitySceneSnapshots.Capture(view);
            var plan = CommunityBuildingGenerator.Generate(source, pending, library!.Buildings, furniture, Array.Empty<Guid>(), position);
            if (Apply(source, plan))
            {
                Cancel();
            }
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or IOException)
        {
            view.CommunityStatus.Text = error.Message;
        }
        return true;
    }
    private bool Apply(CommunitySceneSnapshot source, CommunityBuildingPlan plan)
    {
        if (plan.Buildings == 0 && plan.Furniture == 0)
        {
            view.CommunityStatus.Text = plan.Skipped.Count == 0 ? "No eligible empty lots or houses were found." : string.Join(" ", plan.Skipped);
            return false;
        }
        string json = SceneWorldDocument.Write(source.Document, SceneWorldDocument.ReadModels(source.Document).Concat(plan.Models), WorldPathSerialization.Read(SceneWorldDocument.ReadPaths(source.Document)));
        view.Controller.Files.Restore(json);
        view.CommunitySurface.Models.Select(view.CommunitySurface.Models.Items.Single(m => m.InstanceId == plan.Models[0].InstanceId));
        view.Controller.Camera.FrameAll();
        view.CommunityStatus.Text = $"Added {plan.Buildings} buildings and {plan.Furniture} furniture items. {plan.Skipped.Count} occupied, obstructed or incompatible lots/houses skipped. Buildings and furniture remain individually editable; contents follow their parent.";
        return true;
    }
    public bool FurnishHouses()
    {
        Cancel();
        try
        {
            var source = CommunitySceneSnapshots.Capture(view);
            var models = SceneWorldDocument.ReadModels(source.Document);
            var houses = models.Where(m => BuildingDocument.IsBuilding(m.ModelPath) && CommunityHouseFurniture.IsHouse(BuildingDocument.Read(m.ModelPath))).ToArray();
            if (houses.Length == 0)
            {
                view.CommunityStatus.Text = "No residential houses are present. Add or populate houses first.";
                return false;
            }
            var assets = new CommunityBuildingLibrary().ReadFurniture();
            var plan = new CommunityBuildingPlan();
            foreach (var house in houses)
            {
                if (models.Any(m => m.ParentInstanceId == house.InstanceId))
                {
                    plan.Skipped.Add(house.Name + " already has contents.");
                    continue;
                }
                var items = CommunityHouseFurniture.Generate(house, BuildingDocument.Read(house.ModelPath), assets);
                plan.Models.AddRange(items);
                plan.Furniture += items.Count;
            }
            return Apply(source, plan);
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException)
        {
            view.CommunityStatus.Text = error.Message;
            return false;
        }
    }
    public void Cancel()
    {
        pending = null;
        view.CommunitySurface.Cursor = null;
    }
}
