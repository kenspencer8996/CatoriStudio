using ViewDesignerTool.Objects.Data;

namespace Catori.Studio.Dev.Data;

/// <summary>Resolves the concrete control name for placed scene controls.</summary>
public static class SceneControlTypeResolver
{
    public static string Resolve(SceneGeometryEntity item)
    {
        if (!string.IsNullOrWhiteSpace(item.ControlType))
        {
            return item.ControlType.Trim();
        }
        string? kind = item.ControlProperties?.GetProperty("ComponentKind");
        if (string.IsNullOrWhiteSpace(kind))
        {
            kind = item.ItemType;
        }
        if (string.IsNullOrWhiteSpace(kind))
        {
            kind = item.MajorItemType;
        }
        string name = (kind ?? string.Empty).Trim();
        if (name.EndsWith("UC", StringComparison.Ordinal))
        {
            return name;
        }
        switch (name.ToLowerInvariant())
        {
            case "airplane": return "AirplaneUC";
            case "avatar":
            case "person": return "PersonUC";
            case "robot": return "RoboticArmUC";
            case "factorycontrolpanel": return "FactoryControlPanelUC";
            case "ticketkiosk": return "TicketKioskUC";
            case "constructionequipment": return "ConstructionEquipUC";
            case "constructionmachine": return "ConstructionMachineUC";
            case "vehicletracked": return "VehicleTracked_UC";
            case "vehiclewheeled": return "VehicleWheeled_UC";
            case "product": return "ProductUC";
            case "clothes": return "Clothes_UC";
            case "food": return "Food_UC";
            case "ticket": return "Ticket_UC";
            case "label": return "GenericLabelUC";
            case "image": return "Image";
            default: throw new InvalidOperationException($"Specify the actual ControlType for scene control '{item.ItemName}'.");
        }
    }
}
