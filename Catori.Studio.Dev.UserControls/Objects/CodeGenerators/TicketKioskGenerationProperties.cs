using System.Text.Json;
using System.Xml.Linq;
using Catori.Studio.Dev.Data.Entities;
using CatoriUCLibrary.Objects;
using CatoriUCLibrary.Views.Tickets;

namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class TicketKioskGenerationProperties
{
    public static void Apply(XElement control, SceneControlEntity source)
    {
        var properties = source.ControlProperties;
        string? nested = properties.GetProperty("ControlProperties");
        var configuration = !string.IsNullOrWhiteSpace(nested)
            ? TicketKioskProperties.Normalize(JsonSerializer.Deserialize<ControlProperties>(nested)
                ?? throw new InvalidOperationException("Ticket kiosk properties are empty."))
            : TicketKioskProperties.Create(properties.GetProperty("Destination") ?? properties.GetProperty("TicketDestination") ?? "Beach",
                decimal.Parse(properties.GetProperty("Cost") ?? properties.GetProperty("TicketCost") ?? "0", System.Globalization.CultureInfo.InvariantCulture));
        control.SetAttributeValue("ControlProperties", null);
        control.SetAttributeValue("Destination", configuration.GetProperty("Destination"));
        control.SetAttributeValue("Cost", configuration.GetProperty("Cost"));
    }
}
