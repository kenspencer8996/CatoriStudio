using CatoriUCLibrary.Objects;
using CatoriUCLibrary.Views.Tickets;

namespace Catori.Studio.Dev.UserControls.Objects;

/// <summary>Reads new kiosk bags first, falling back to legacy metadata only when absent.</summary>
public static class TicketKioskMetadata
{
    public static ControlProperties Read(LayoutComponentMetadata? metadata)
    {
        return metadata?.ControlProperties is { } properties
            ? TicketKioskProperties.Normalize(properties)
            : TicketKioskProperties.Create(metadata?.TicketDestination ?? "Beach", metadata?.TicketCost ?? 0m);
    }

    public static LayoutComponentMetadata Write(LayoutComponentMetadata metadata, ControlProperties properties)
    {
        return metadata with { ControlProperties = TicketKioskProperties.Normalize(properties) };
    }
}
