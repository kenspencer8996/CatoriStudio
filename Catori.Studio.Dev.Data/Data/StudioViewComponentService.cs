using CatoriUCLibrary.Views;
namespace Catori.Studio.Dev.Data.Data;

public sealed class StudioViewComponentService
{
    private readonly StudioViewComponentRepository _repository;
    public StudioViewComponentService()
    {
        _repository = new();
    }
    public IReadOnlyList<StudioViewComponentModel> GetAll()
    {
        IReadOnlyList<StudioViewComponentModel> results;
        results = _repository.GetAll().Select(ToModel).ToList();
        return results;
    }

    public void EnsureBuiltInComponents()
    {
        var components = GetAll();
        if (!components.Any(component => component.DefinitionPath == "builtin://ClothesTreeUC"))
        {
            Save(new StudioViewComponentModel
            {
                Name = "Clothes Tree",
                ImagePath = "/CatoriUCLibrary;component/Images/ClothesTree.png",
                Description = "Build outfits from downloadable garment packages and drag a hanger's outfit onto an avatar.",
                InitialWidth = 780,
                InitialHeight = 480,
                ComponentKind = "ClothesTreeUC",
                DefinitionPath = "builtin://ClothesTreeUC"
            });
        }
        if (!components.Any(component => component.DefinitionPath == "builtin://Airplane3DUC"))
        {
            Save(new StudioViewComponentModel
            {
                Name = "3D Airliner",
                ImagePath = "/CatoriUCLibrary;component/Images/PilotAirplane.png",
                Description = "3D propeller airliner with cabin, boarding, camera views and retractable landing gear.",
                InitialWidth = 600,
                InitialHeight = 340,
                ComponentKind = "Airplane3DUC",
                DefinitionPath = "builtin://Airplane3DUC"
            });
        }
        if (!components.Any(component => component.DefinitionPath == "builtin://PilotAirplaneUC"))
        {
            Save(new StudioViewComponentModel
            {
                Name = "Pilot Airplane",
                ImagePath = "/CatoriUCLibrary;component/Images/PilotAirplane.png",
                Description = "Drop an avatar to fly from the cockpit. Right stick: bank/pitch. Left stick: throttle. B: return.",
                InitialWidth = 300,
                InitialHeight = 180,
                ComponentKind = "PilotAirplaneUC",
                DefinitionPath = "builtin://PilotAirplaneUC"
            });
        }
        if (!components.Any(component => string.Equals(component.Name, "SimpleCar", StringComparison.OrdinalIgnoreCase)))
        {
            Save(new StudioViewComponentModel
            {
                Name = "SimpleCar",
                ImagePath = @"C:\Development\Gaming\Images\Vechicles\CarRed.png",
                Description = "Red car. Right-click to assign a movement path and start driving.",
                InitialWidth = 240,
                InitialHeight = 120,
                ComponentKind = "Image",
                DefinitionPath = "builtin://SimpleCar"
            });
        }

        if (!components.Any(component => string.Equals(component.ComponentKind, "TicketKiosk", StringComparison.OrdinalIgnoreCase)))
        {
            Save(new StudioViewComponentModel
            {
                Name = "Ticket Kiosk",
                ImagePath = "/Catori.Studio.Dev.UserControls;component/Images/ComponentsToolbarIcon.png",
                Description = "Airport ticket kiosk with configurable destination and cost.",
                InitialWidth = 220,
                InitialHeight = 280,
                ComponentKind = "TicketKiosk",
                DefinitionPath = "builtin://TicketKioskUC"
            });
        }
        if (!components.Any(component => string.Equals(component.ComponentKind, "Robot", StringComparison.OrdinalIgnoreCase)))
        {
            Save(new StudioViewComponentModel
            {
                Name = "Robot Arm",
                ImagePath = "/Catori.Studio.Dev.UserControls;component/Images/factoryControlIcon.png",
                Description = "Robot arm with editable joints, saved poses, and pickup/drop path connections.",
                InitialWidth = 400,
                InitialHeight = 300,
                ComponentKind = "Robot",
                DefinitionPath = "builtin://RoboticArmUC"
            });
        }
    }
    public long Save(StudioViewComponentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        model.Name=model.Name.Trim();model.ImagePath=model.ImagePath.Trim();model.Description=model.Description.Trim();
        if(string.IsNullOrWhiteSpace(model.Name))throw new InvalidOperationException("Name is required.");
        if(string.IsNullOrWhiteSpace(model.ImagePath))throw new InvalidOperationException("Image path is required.");
        if(model.InitialWidth<=0||model.InitialHeight<=0)throw new InvalidOperationException("Initial width and height must be greater than zero.");
        var entity=ToEntity(model);
        try{return model.StudioLayoutComponentId=_repository.Save(entity);}
        catch(Microsoft.Data.Sqlite.SqliteException ex) when(ex.SqliteErrorCode==19)
        {throw new InvalidOperationException($"A Studio layout component named '{model.Name}' already exists.",ex);}
    }
    public bool Delete(long id)
    {
        bool result = false;
        _repository.Delete(id);
        return result;
    }
    private static StudioViewComponentModel ToModel(StudioViewComponentEntity value)
    {
        StudioViewComponentModel result =new()
        { StudioLayoutComponentId = value.StudioLayoutComponentId, 
            Name = value.Name, 
            ImagePath = value.ImagePath, 
            Description = value.Description, 
            InitialWidth = value.InitialWidth, 
            InitialHeight = value.InitialHeight,
            ComponentKind = value.ComponentKind, 
            DefinitionPath = value.DefinitionPath };
        return result;
    }
    private static StudioViewComponentEntity ToEntity(StudioViewComponentModel value)=>new()
    {StudioLayoutComponentId=value.StudioLayoutComponentId,Name=value.Name,ImagePath=value.ImagePath,Description=value.Description,InitialWidth=value.InitialWidth,InitialHeight=value.InitialHeight,ComponentKind=value.ComponentKind,DefinitionPath=value.DefinitionPath};
}
