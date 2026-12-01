namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public static class TripReturnGenerator
{
    public static string Render(string locationName)
    {
        if (!string.Equals(locationName, "BeachShops", StringComparison.Ordinal)
            && !string.Equals(locationName, "MountainShops", StringComparison.Ordinal))
        {
            return "";
        }
        return """
            <Button x:Name="ReturnToAirportButton" Canvas.Left="12" Canvas.Top="12"
                    Panel.ZIndex="20000" Padding="16,10" FontSize="22" FontWeight="SemiBold"
                    Content="Return to Airport" ToolTip="Return instantly and clear your ticket"
                    Click="ReturnTravelerToAirport_Click" />
            """;
    }
}

